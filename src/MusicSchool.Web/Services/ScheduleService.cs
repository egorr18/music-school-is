using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Models;

namespace MusicSchool.Web.Services;

/// <summary>
/// Бізнес-правила розкладу:
///  1) аудиторія не може мати два заняття, що перетинаються в часі;
///  2) викладач не може вести два заняття одночасно;
///  3) заняття з інструмента, що потребує фортепіано, ставиться лише в аудиторію з фортепіано;
///  а також учень не може бути на двох заняттях одночасно, і заняття має вкладатися в 08:00–20:00.
/// Унікальний індекс у БД ловить лише точний збіг часу, а тут перевіряються перетини інтервалів.
/// </summary>
public class ScheduleService(AppDbContext db)
{
    /// <summary>Ім'я спільного блокування (sp_getapplock) для всіх операцій, що змінюють розклад.</summary>
    public const string LockResource = "MusicSchool.Schedule";

    /// <summary>Дані запису, потрібні для перевірок (можуть бути ще не збережені — при редагуванні запису).</summary>
    private sealed record EnrollmentInfo(int Id, int StudentId, int? TeacherId, string Status, string CourseName, bool RequiresPiano);

    /// <summary>Чи перетинаються інтервали [aStart, aStart+aDur) і [bStart, bStart+bDur).</summary>
    public static bool Overlaps(TimeOnly aStart, int aDur, TimeOnly bStart, int bDur) =>
        aStart < bStart.AddMinutes(bDur) && bStart < aStart.AddMinutes(aDur);

    /// <summary>
    /// Виконує перевірку й збереження розкладу в одній транзакції під ексклюзивним блокуванням застосунку
    /// (sp_getapplock, власник — транзакція). Два адміністратори не можуть одночасно побачити вільну аудиторію
    /// й обидва зберегти заняття з перетином: другий чекає, доки перший завершить транзакцію, і тоді вже бачить
    /// нове заняття. Блокування спільне для форми заняття та зміни запису (викладач/учень/програма).
    /// Якщо work повертає false (знайдено конфлікти), транзакція відкочується.
    /// Повертає false, якщо блокування не вдалося отримати за 15 с.
    /// </summary>
    public async Task<bool> InScheduleLockAsync(Func<Task<bool>> work)
    {
        if (!db.Database.IsRelational())   // EF InMemory у модульних тестах не підтримує транзакцій
        {
            await work();
            return true;
        }
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();   // повторна спроба (після тимчасової помилки) починається з чистого стану
            await using var tx = await db.Database.BeginTransactionAsync();
            var result = new SqlParameter("@r", System.Data.SqlDbType.Int) { Direction = System.Data.ParameterDirection.Output };
            await db.Database.ExecuteSqlRawAsync(
                "EXEC @r = sp_getapplock @Resource = N'" + LockResource + "', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000",
                result);
            if ((int)result.Value < 0) { await tx.RollbackAsync(); return false; }
            if (await work()) await tx.CommitAsync();
            else await tx.RollbackAsync();
            return true;
        });
    }

    public async Task<List<string>> CheckAsync(Lesson lesson)
    {
        var problems = new List<string>();
        if (!Domain.LessonDurations.Contains(lesson.DurationMin))
            problems.Add("Тривалість заняття: 30, 45, 60 або 90 хвилин.");
        if (lesson.StartTime < Domain.DayStart || lesson.StartTime.AddMinutes(lesson.DurationMin) > Domain.DayEnd
            || lesson.StartTime.AddMinutes(lesson.DurationMin) < lesson.StartTime)
            problems.Add("Заняття має починатися не раніше 08:00 і закінчуватися не пізніше 20:00.");
        if (lesson.Day is < 1 or > 7) problems.Add("Оберіть день тижня.");

        var info = await db.Enrollments.AsNoTracking().Where(e => e.Id == lesson.EnrollmentId)
            .Select(e => new EnrollmentInfo(e.Id, e.StudentId, e.TeacherId, e.Status, e.Course!.Name, e.Course.Instrument!.RequiresPiano))
            .FirstOrDefaultAsync();
        var room = await db.Classrooms.AsNoTracking().FirstOrDefaultAsync(c => c.Id == lesson.ClassroomId);
        if (info is null || room is null)
        {
            problems.Add("Оберіть запис і аудиторію.");
            return problems;
        }
        if (info.Status != Domain.EnrollmentStatus.Active)
            problems.Add($"Запис має статус «{info.Status}»: заняття ставлять лише для учнів, які навчаються.");
        problems.AddRange(await ConflictsAsync(lesson, info, room, excludeSameEnrollment: false));
        return problems.Distinct().ToList();
    }

    /// <summary>
    /// Перевірка вже запланованих занять запису після його зміни (новий викладач, учень, програма або
    /// повернення до статусу «навчається»): чи не з'являються перетини в нового викладача/учня
    /// і чи підходять аудиторії для нової програми. Запис ще не збережено — беремо значення з форми.
    /// </summary>
    public async Task<List<string>> CheckEnrollmentChangeAsync(Enrollment e)
    {
        if (e.Id == 0 || e.Status != Domain.EnrollmentStatus.Active) return [];
        var lessons = await db.Lessons.AsNoTracking().Where(l => l.EnrollmentId == e.Id).OrderBy(l => l.Day).ThenBy(l => l.StartTime).ToListAsync();
        if (lessons.Count == 0) return [];
        var course = await db.Courses.AsNoTracking().Where(c => c.Id == e.CourseId)
            .Select(c => new { c.Name, c.Instrument!.RequiresPiano }).FirstOrDefaultAsync();
        if (course is null) return [];
        var info = new EnrollmentInfo(e.Id, e.StudentId, e.TeacherId, e.Status, course.Name, course.RequiresPiano);
        var problems = new List<string>();
        foreach (var l in lessons)
        {
            var room = await db.Classrooms.AsNoTracking().FirstAsync(c => c.Id == l.ClassroomId);
            foreach (var p in await ConflictsAsync(l, info, room, excludeSameEnrollment: true))
                problems.Add($"Заняття {Domain.DayShort[l.Day]} {l.StartTime:HH\\:mm}: {p}");
        }
        return problems.Distinct().ToList();
    }

    private async Task<List<string>> ConflictsAsync(Lesson lesson, EnrollmentInfo info, Classroom room, bool excludeSameEnrollment)
    {
        var problems = new List<string>();
        if (info.RequiresPiano && !room.HasPiano)
            problems.Add($"Для програми «{info.CourseName}» потрібна аудиторія з фортепіано, а в {room.Number} його немає.");

        // Усі заняття цього дня, що стосуються тієї ж аудиторії, викладача або учня (крім самого заняття
        // і, при зміні запису, інших занять цього ж запису — вони переходять разом із ним)
        var sameDay = await db.Lessons.AsNoTracking()
            .Where(l => l.Day == lesson.Day && l.Id != lesson.Id && (!excludeSameEnrollment || l.EnrollmentId != info.Id) &&
                        (l.ClassroomId == lesson.ClassroomId ||
                         (info.TeacherId != null && l.Enrollment!.TeacherId == info.TeacherId) ||
                         l.Enrollment!.StudentId == info.StudentId))
            .Select(l => new
            {
                l.ClassroomId, Room = l.Classroom!.Number, l.StartTime, l.DurationMin,
                l.Enrollment!.TeacherId, Teacher = l.Enrollment.Teacher!.FullName,
                l.Enrollment.StudentId, Student = l.Enrollment.Student!.FullName
            })
            .ToListAsync();

        foreach (var o in sameDay.Where(o => Overlaps(lesson.StartTime, lesson.DurationMin, o.StartTime, o.DurationMin)))
        {
            var span = $"{o.StartTime:HH\\:mm}–{o.StartTime.AddMinutes(o.DurationMin):HH\\:mm}";
            if (o.ClassroomId == lesson.ClassroomId)
                problems.Add($"Аудиторія {o.Room} зайнята {span} ({o.Student}, викл. {ShortName(o.Teacher)}).");
            else if (info.TeacherId != null && o.TeacherId == info.TeacherId)
                problems.Add($"Викладач {ShortName(o.Teacher)} у цей час веде заняття {span} в ауд. {o.Room}.");
            else if (o.StudentId == info.StudentId)
                problems.Add($"Учень {o.Student} у цей час уже має заняття {span} в ауд. {o.Room}.");
        }
        return problems;
    }

    /// <summary>«Коваленко Ірина Петрівна» → «Коваленко І. П.»</summary>
    public static string ShortName(string? full)
    {
        if (string.IsNullOrWhiteSpace(full)) return "—";
        var p = full.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return p.Length switch
        {
            1 => p[0],
            2 => $"{p[0]} {p[1][0]}.",
            _ => $"{p[0]} {p[1][0]}. {p[2][0]}."
        };
    }
}

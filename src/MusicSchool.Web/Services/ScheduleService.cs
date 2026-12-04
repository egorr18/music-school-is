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
    /// <summary>Чи перетинаються інтервали [aStart, aStart+aDur) і [bStart, bStart+bDur).</summary>
    public static bool Overlaps(TimeOnly aStart, int aDur, TimeOnly bStart, int bDur) =>
        aStart < bStart.AddMinutes(bDur) && bStart < aStart.AddMinutes(aDur);

    public async Task<List<string>> CheckAsync(Lesson lesson)
    {
        var problems = new List<string>();
        if (!Domain.LessonDurations.Contains(lesson.DurationMin))
            problems.Add("Тривалість заняття: 30, 45, 60 або 90 хвилин.");
        if (lesson.StartTime < Domain.DayStart || lesson.StartTime.AddMinutes(lesson.DurationMin) > Domain.DayEnd
            || lesson.StartTime.AddMinutes(lesson.DurationMin) < lesson.StartTime)
            problems.Add("Заняття має починатися не раніше 08:00 і закінчуватися не пізніше 20:00.");
        if (lesson.Day is < 1 or > 7) problems.Add("Оберіть день тижня.");

        var enrollment = await db.Enrollments.AsNoTracking()
            .Include(e => e.Course!).ThenInclude(c => c.Instrument)
            .Include(e => e.Student).Include(e => e.Teacher)
            .FirstOrDefaultAsync(e => e.Id == lesson.EnrollmentId);
        var room = await db.Classrooms.AsNoTracking().FirstOrDefaultAsync(c => c.Id == lesson.ClassroomId);
        if (enrollment is null || room is null)
        {
            problems.Add("Оберіть запис і аудиторію.");
            return problems;
        }
        if (enrollment.Status != Domain.EnrollmentStatus.Active)
            problems.Add($"Запис має статус «{enrollment.Status}»: заняття ставлять лише для учнів, які навчаються.");

        if (enrollment.Course!.Instrument!.RequiresPiano && !room.HasPiano)
            problems.Add($"Для програми «{enrollment.Course.Name}» потрібна аудиторія з фортепіано, а в {room.Number} його немає.");

        // Усі заняття цього дня, що стосуються тієї ж аудиторії, викладача або учня (крім самого заняття)
        var sameDay = await db.Lessons.AsNoTracking()
            .Where(l => l.Day == lesson.Day && l.Id != lesson.Id &&
                        (l.ClassroomId == lesson.ClassroomId ||
                         (enrollment.TeacherId != null && l.Enrollment!.TeacherId == enrollment.TeacherId) ||
                         l.Enrollment!.StudentId == enrollment.StudentId))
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
            else if (enrollment.TeacherId != null && o.TeacherId == enrollment.TeacherId)
                problems.Add($"Викладач {ShortName(o.Teacher)} у цей час веде заняття {span} в ауд. {o.Room}.");
            else if (o.StudentId == enrollment.StudentId)
                problems.Add($"Учень {o.Student} у цей час уже має заняття {span} в ауд. {o.Room}.");
        }
        return problems.Distinct().ToList();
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

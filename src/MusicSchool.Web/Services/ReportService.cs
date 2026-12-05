using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Models;

namespace MusicSchool.Web.Services;

// ---------- Рядки результатів звітів (атрибут Display задає заголовок колонки в таблиці та CSV) ----------

public record ScheduleRow(
    [property: Display(Name = "День")] string Day,
    [property: Display(Name = "Початок")] TimeOnly Start,
    [property: Display(Name = "Кінець")] TimeOnly End,
    [property: Display(Name = "Аудиторія")] string Room,
    [property: Display(Name = "Викладач")] string Teacher,
    [property: Display(Name = "Учень")] string Student,
    [property: Display(Name = "Програма")] string Course);

public record DebtorRow(
    [property: Display(Name = "Учень")] string Student,
    [property: Display(Name = "Телефон батьків")] string Phone,
    [property: Display(Name = "Неоплачених програм")] int Programs,
    [property: Display(Name = "Борг, грн")] decimal Debt);

public record InstrumentStatRow(
    [property: Display(Name = "Категорія")] string Category,
    [property: Display(Name = "Інструмент")] string Instrument,
    [property: Display(Name = "Учнів")] int Students,
    [property: Display(Name = "Записів")] int Enrollments);

public record TeacherLoadRow(
    [property: Display(Name = "Викладач")] string Teacher,
    [property: Display(Name = "Відділ")] string Department,
    [property: Display(Name = "Занять/тиж")] int Lessons,
    [property: Display(Name = "Годин/тиж")] decimal Hours,
    [property: Display(Name = "Учнів")] int Students,
    [property: Display(Name = "Ставка, грн")] decimal Salary,
    [property: Display(Name = "Вартість години, грн")] decimal HourCost);

public record FinanceRow(
    [property: Display(Name = "Програма")] string Course,
    [property: Display(Name = "Спосіб оплати")] string Method,
    [property: Display(Name = "Кількість оплат")] int Count,
    [property: Display(Name = "Сума, грн")] decimal Total,
    [property: Display(Name = "Середня оплата, грн")] decimal Average);

public record PerformanceRow(
    [property: Display(Name = "Викладач")] string Teacher,
    [property: Display(Name = "Програма")] string Course,
    [property: Display(Name = "Оцінок")] int Count,
    [property: Display(Name = "Середній бал")] double Average,
    [property: Display(Name = "Мін.")] int Min,
    [property: Display(Name = "Макс.")] int Max);

/// <summary>Рядок пошуку учнів. Для викладача телефон батьків і борг не заповнюються (null).</summary>
public record StudentSearchRow(
    [property: Display(Name = "Id")] int Id,
    [property: Display(Name = "Учень")] string FullName,
    [property: Display(Name = "Вік")] int Age,
    [property: Display(Name = "Телефон батьків")] string? Phone,
    [property: Display(Name = "Програми")] string Programs,
    [property: Display(Name = "Борг")] bool? HasDebt);

/// <summary>CSV для викладача: без фінансів і телефону батьків.</summary>
public record TeacherStudentRow(
    [property: Display(Name = "Id")] int Id,
    [property: Display(Name = "Учень")] string FullName,
    [property: Display(Name = "Вік")] int Age,
    [property: Display(Name = "Програми")] string Programs);

public record RoomLoadRow(
    [property: Display(Name = "Аудиторія")] string Room,
    [property: Display(Name = "Фортепіано")] bool HasPiano,
    [property: Display(Name = "Пн, %")] int Mon,
    [property: Display(Name = "Вт, %")] int Tue,
    [property: Display(Name = "Ср, %")] int Wed,
    [property: Display(Name = "Чт, %")] int Thu,
    [property: Display(Name = "Пт, %")] int Fri,
    [property: Display(Name = "Сб, %")] int Sat,
    [property: Display(Name = "За тиждень, %")] int Week);


/// <summary>
/// Інформаційно-пошукові запити. Усі написані через LINQ: EF Core перетворює їх на SQL
/// з JOIN, WHERE, GROUP BY та агрегатними функціями. Параметри фільтрів потрапляють у SQL
/// як параметри (@p0…), тож SQL-ін'єкція неможлива. AsNoTracking: дані лише читаються.
/// Параметр teacherScope (для ролі «Викладач») обмежує дані ЧИННИМИ призначеннями викладача:
/// записами зі статусом «навчається» або «призупинено», де він вказаний викладачем.
/// Завершений запис доступу не дає. Фінансові дані й телефон батьків викладач не отримує.
/// </summary>
public class ReportService(AppDbContext db, PaymentService payments)
{
    // 1. Розклад викладача / аудиторії на тиждень
    public async Task<List<ScheduleRow>> ScheduleAsync(int? teacherId, int? classroomId, int? day, int? teacherScope)
    {
        var raw = await db.Lessons.AsNoTracking()
            .Where(l => teacherScope == null || l.Enrollment!.TeacherId == teacherScope)
            .Where(l => teacherId == null || l.Enrollment!.TeacherId == teacherId)
            .Where(l => classroomId == null || l.ClassroomId == classroomId)
            .Where(l => day == null || l.Day == day)
            .OrderBy(l => l.Day).ThenBy(l => l.StartTime).ThenBy(l => l.Classroom!.Number)
            .Select(l => new
            {
                l.Day, l.StartTime, l.DurationMin, Room = l.Classroom!.Number,
                Teacher = l.Enrollment!.Teacher!.FullName, Student = l.Enrollment.Student!.FullName, Course = l.Enrollment.Course!.Name
            })
            .ToListAsync();
        return raw.Select(r => new ScheduleRow(Domain.DayNames[r.Day], r.StartTime, r.StartTime.AddMinutes(r.DurationMin),
            r.Room, r.Teacher ?? "—", r.Student, r.Course)).ToList();
    }

    // 2. Боржники за місяць із сумою боргу (GROUP BY учень)
    public Task<List<DebtorRow>> DebtorsAsync(DateOnly month, int? departmentId, int? courseId, int? teacherScope) =>
        DebtorsQuery(month, departmentId, courseId, teacherScope).ToListAsync();

    public IQueryable<DebtorRow> DebtorsQuery(DateOnly month, int? departmentId, int? courseId, int? teacherScope) =>
        payments.UnpaidEnrollments(month).AsNoTracking()
            .Where(e => teacherScope == null || e.TeacherId == teacherScope)
            .Where(e => departmentId == null || e.Teacher!.DepartmentId == departmentId)
            .Where(e => courseId == null || e.CourseId == courseId)
            .Select(e => new { e.StudentId, e.Student!.FullName, e.Student.ParentPhone, e.Course!.MonthlyFee })
            .GroupBy(e => new { e.StudentId, e.FullName, e.ParentPhone })
            .Select(g => new { g.Key.FullName, g.Key.ParentPhone, Count = g.Count(), Debt = g.Sum(e => e.MonthlyFee) })
            .OrderByDescending(r => r.Debt).ThenBy(r => r.FullName)
            .Select(r => new DebtorRow(r.FullName, r.ParentPhone, r.Count, r.Debt))
            ;

    // 3. Кількість учнів за інструментами та категоріями
    public Task<List<InstrumentStatRow>> StudentsByInstrumentAsync(string? status) =>
        db.Enrollments.AsNoTracking()
            .Where(e => status == null || e.Status == status)
            .GroupBy(e => new { e.Course!.Instrument!.Category, e.Course.Instrument.Name })
            .Select(g => new { g.Key.Category, g.Key.Name, Students = g.Select(e => e.StudentId).Distinct().Count(), N = g.Count() })
            .OrderBy(r => r.Category).ThenByDescending(r => r.Students)
            .Select(r => new InstrumentStatRow(r.Category, r.Name, r.Students, r.N))
            .ToListAsync();

    // 4. Навантаження викладачів: години на тиждень і вартість години
    public async Task<List<TeacherLoadRow>> TeacherLoadAsync(int? departmentId, bool sortByHours = true)
    {
        var raw = await db.Teachers.AsNoTracking()
            .Where(t => departmentId == null || t.DepartmentId == departmentId)
            .Select(t => new
            {
                t.FullName, Department = t.Department!.Name, t.Salary,
                Lessons = t.Enrollments.SelectMany(e => e.Lessons).Count(),
                Minutes = t.Enrollments.SelectMany(e => e.Lessons).Sum(l => (int?)l.DurationMin) ?? 0,
                Students = t.Enrollments.Where(e => e.Status == Domain.EnrollmentStatus.Active).Select(e => e.StudentId).Distinct().Count()
            })
            .ToListAsync();
        var rows = raw.Select(r =>
        {
            var hours = Math.Round(r.Minutes / 60m, 1);
            var hourCost = hours > 0 ? Math.Round(r.Salary / (hours * 4.33m), 0) : 0;
            return new TeacherLoadRow(r.FullName, r.Department ?? "—", r.Lessons, hours, r.Students, r.Salary, hourCost);
        });
        return (sortByHours ? rows.OrderByDescending(r => r.Hours) : rows.OrderBy(r => r.Teacher)).ToList();
    }

    // 5. Фінансовий звіт за період
    public Task<List<FinanceRow>> FinanceAsync(DateOnly from, DateOnly to, string? method) =>
        FinanceQuery(from, to, method).ToListAsync();

    public IQueryable<FinanceRow> FinanceQuery(DateOnly from, DateOnly to, string? method) =>
        db.Payments.AsNoTracking()
            .Where(p => p.PaymentDate >= from && p.PaymentDate <= to)
            .Where(p => method == null || p.Method == method)
            .GroupBy(p => new { Course = p.Enrollment!.Course!.Name, p.Method })
            .Select(g => new { g.Key.Course, g.Key.Method, N = g.Count(), Total = g.Sum(p => p.Amount), Avg = g.Average(p => p.Amount) })
            .OrderByDescending(r => r.Total)
            .Select(r => new FinanceRow(r.Course, r.Method, r.N, r.Total, r.Avg))
            ;

    // 6. Успішність: середня оцінка за викладачами й програмами (HAVING COUNT >= minCount).
    // Кожна оцінка належить рівно одному запису — тому, за яким учень виступав (EventParticipants.EnrollmentId).
    // Тому JOIN не множить оцінку на всі програми учня. Оцінки без запису до звіту не потрапляють:
    // їх показує UnlinkedGradesAsync як «потребують звірки».
    public Task<List<PerformanceRow>> PerformanceAsync(DateTime dateFrom, DateTime dateTo, int minCount, int? teacherScope) =>
        GradedInPeriod(dateFrom, dateTo)
            .Where(p => p.EnrollmentId != null && p.Enrollment!.TeacherId != null)
            .Where(p => teacherScope == null || p.Enrollment!.TeacherId == teacherScope)
            .GroupBy(p => new { p.Enrollment!.TeacherId, Teacher = p.Enrollment.Teacher!.FullName, p.Enrollment.CourseId, Course = p.Enrollment.Course!.Name })
            .Where(g => g.Count() >= minCount)
            .Select(g => new
            {
                g.Key.Teacher, g.Key.Course, N = g.Count(),
                Avg = g.Average(p => (double)p.Grade!.Value), Min = g.Min(p => (int)p.Grade!.Value), Max = g.Max(p => (int)p.Grade!.Value)
            })
            .OrderByDescending(r => r.Avg).ThenBy(r => r.Teacher)
            .Select(r => new PerformanceRow(r.Teacher, r.Course, r.N, Math.Round(r.Avg, 2), r.Min, r.Max))
            .ToListAsync();

    /// <summary>Оцінки за період без прив'язки до програми (або без викладача в записі): потребують ручної звірки.</summary>
    public Task<int> UnlinkedGradesAsync(DateTime dateFrom, DateTime dateTo) =>
        GradedInPeriod(dateFrom, dateTo).CountAsync(p => p.EnrollmentId == null || p.Enrollment!.TeacherId == null);

    private IQueryable<EventParticipant> GradedInPeriod(DateTime dateFrom, DateTime dateTo) =>
        db.EventParticipants.AsNoTracking()
            .Where(p => p.Grade != null && p.Event!.EventDate >= dateFrom && p.Event.EventDate <= dateTo
                        && Domain.EventType.Graded.Contains(p.Event.Type));

    // 7. Розширений пошук учнів за кількома критеріями одночасно.
    // Для викладача: лише учні з його чинними записами; критерії «інструмент» і «статус» перевіряються
    // тільки за його записами; пошук за телефоном батьків і фільтр боргу не застосовуються.
    public IQueryable<Student> SearchStudents(StudentFilter f, int? teacherScope)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var month = PaymentService.CurrentMonth;
        const string active = Domain.EnrollmentStatus.Active, paused = Domain.EnrollmentStatus.Paused;
        var q = db.Students.AsNoTracking();
        if (teacherScope is int ts)
        {
            q = q.Where(s => s.Enrollments.Any(e => e.TeacherId == ts && (e.Status == active || e.Status == paused)));
            if (!string.IsNullOrWhiteSpace(f.Q))
            {
                var term = f.Q.Trim();
                q = q.Where(s => s.FullName.Contains(term));
            }
            if (f.InstrumentId is int ti)
                q = q.Where(s => s.Enrollments.Any(e => e.TeacherId == ts && (e.Status == active || e.Status == paused) && e.Course!.InstrumentId == ti));
            if (!string.IsNullOrEmpty(f.Status))
                q = q.Where(s => s.Enrollments.Any(e => e.TeacherId == ts && e.Status == f.Status && (e.Status == active || e.Status == paused)));
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(f.Q))
            {
                var term = f.Q.Trim();
                q = q.Where(s => s.FullName.Contains(term) || s.ParentPhone.Contains(term));
            }
            if (f.InstrumentId is int i) q = q.Where(s => s.Enrollments.Any(e => e.Course!.InstrumentId == i));
            if (f.TeacherId is int t) q = q.Where(s => s.Enrollments.Any(e => e.TeacherId == t));
            if (!string.IsNullOrEmpty(f.Status)) q = q.Where(s => s.Enrollments.Any(e => e.Status == f.Status));
            if (f.HasDebt is bool debt)
                q = q.Where(s => s.Enrollments.Any(e => e.Status == active && !e.Payments.Any(p => p.PeriodMonth == month)) == debt);
        }
        if (f.AgeFrom is int a) q = q.Where(s => s.BirthDate <= today.AddYears(-a));
        if (f.AgeTo is int b) q = q.Where(s => s.BirthDate > today.AddYears(-(b + 1)));
        return q;
    }

    /// <summary>Проєкція результатів пошуку. Викладач бачить лише власні програми учня, без телефону батьків і боргу.</summary>
    public IQueryable<StudentSearchRow> ProjectStudents(IQueryable<Student> q, int? teacherScope)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var month = PaymentService.CurrentMonth;
        const string active = Domain.EnrollmentStatus.Active, paused = Domain.EnrollmentStatus.Paused;
        if (teacherScope is int ts)
            return q.Select(s => new StudentSearchRow(
                s.Id, s.FullName,
                today.Year - s.BirthDate.Year - (s.BirthDate > today.AddYears(-(today.Year - s.BirthDate.Year)) ? 1 : 0),
                null,
                string.Join(", ", s.Enrollments.Where(e => e.TeacherId == ts && (e.Status == active || e.Status == paused))
                    .OrderBy(e => e.Course!.Name).Select(e => e.Course!.Name)),
                null));
        return q.Select(s => new StudentSearchRow(
            s.Id, s.FullName,
            today.Year - s.BirthDate.Year - (s.BirthDate > today.AddYears(-(today.Year - s.BirthDate.Year)) ? 1 : 0),
            s.ParentPhone,
            string.Join(", ", s.Enrollments.OrderBy(e => e.Course!.Name).Select(e => e.Course!.Name)),
            s.Enrollments.Any(e => e.Status == active && !e.Payments.Any(p => p.PeriodMonth == month))));
    }

    // 8. Завантаженість аудиторій за днями тижня (робочий день 08:00–20:00 = 720 хв)
    public async Task<List<RoomLoadRow>> RoomLoadAsync()
    {
        const double dayMinutes = 720;
        var rooms = await db.Classrooms.AsNoTracking().OrderBy(c => c.Number).Select(c => new { c.Id, c.Number, c.HasPiano }).ToListAsync();
        var sums = await db.Lessons.AsNoTracking()
            .GroupBy(l => new { l.ClassroomId, l.Day })
            .Select(g => new { g.Key.ClassroomId, g.Key.Day, Minutes = g.Sum(l => l.DurationMin) })
            .ToListAsync();
        int P(int room, int day) => (int)Math.Round(100 * (sums.FirstOrDefault(s => s.ClassroomId == room && s.Day == day)?.Minutes ?? 0) / dayMinutes);
        return rooms.Select(r => new RoomLoadRow(r.Number, r.HasPiano, P(r.Id, 1), P(r.Id, 2), P(r.Id, 3), P(r.Id, 4), P(r.Id, 5), P(r.Id, 6),
                (int)Math.Round(100 * sums.Where(s => s.ClassroomId == r.Id && s.Day <= 6).Sum(s => s.Minutes) / (dayMinutes * 6))))
            .OrderByDescending(r => r.Week).ToList();
    }

    // ---------- Дашборд ----------
    public record DashboardData(int Students, int ActiveStudents, int Teachers, decimal IncomeThisMonth, decimal IncomeLastMonth,
        int Debtors, decimal DebtTotal, List<(string Month, decimal Sum)> Income, List<(string Name, int Count)> ByCategory,
        List<DashLesson> TodayLessons, int TodayLessonsLeft, List<(int Id, string Title, string Type, DateTime Date, int Participants)> UpcomingEvents,
        byte Today, byte? NextDay, List<DashLesson> NextDayLessons, int WeekLessons)
    {
        /// <summary>Найближче заняття: перше, що ще не закінчилося сьогодні, або перше в наступний день із заняттями.</summary>
        public DashLesson? Next => TodayLessons.FirstOrDefault() ?? NextDayLessons.FirstOrDefault();
    }

    public record DashLesson(int StudentId, string Student, string Course, string Teacher, string Room, byte Day, TimeOnly Start, TimeOnly End);

    /// <summary>Скільки занять показувати у списку на головній (лічильник рахує всі).</summary>
    public const int DashboardLessonsShown = 6;

    public static byte DayOf(DateTime d) => (byte)(d.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)d.DayOfWeek);

    private static async Task<List<DashLesson>> DashLessonsAsync(IQueryable<Lesson> q) =>
        (await q.OrderBy(l => l.StartTime).ThenBy(l => l.Classroom!.Number)
            .Select(l => new
            {
                l.Enrollment!.StudentId, Student = l.Enrollment.Student!.FullName, Course = l.Enrollment.Course!.Name,
                Teacher = l.Enrollment.Teacher!.FullName, Room = l.Classroom!.Number, l.Day, l.StartTime, l.DurationMin
            })
            .ToListAsync())
        .Select(r => new DashLesson(r.StudentId, r.Student, r.Course, r.Teacher ?? "—", r.Room, r.Day, r.StartTime, r.StartTime.AddMinutes(r.DurationMin)))
        .ToList();

    /// <param name="now">Поточний момент (для тестів); за замовчуванням — DateTime.Now.</param>
    public async Task<DashboardData> DashboardAsync(int? teacherScope, DateTime? now = null)
    {
        var month = PaymentService.CurrentMonth;
        const string activeS = Domain.EnrollmentStatus.Active, pausedS = Domain.EnrollmentStatus.Paused;
        var students = teacherScope is int ts0
            ? await db.Students.CountAsync(s => s.Enrollments.Any(e => e.TeacherId == ts0 && (e.Status == activeS || e.Status == pausedS)))
            : await db.Students.CountAsync();
        var active = await db.Students.CountAsync(s => s.Enrollments.Any(e => e.Status == activeS
                                                                              && (teacherScope == null || e.TeacherId == teacherScope)));
        var teachers = await db.Teachers.CountAsync();

        // Фінансові показники (надходження, боржники) — лише для адміністратора
        decimal incThis = 0, incLast = 0;
        List<DebtorRow> debtors = [];
        var income = new List<(string Month, decimal Sum)>();
        if (teacherScope is null)
        {
            incThis = await db.Payments.Where(p => p.PeriodMonth == month).SumAsync(p => (decimal?)p.Amount) ?? 0;
            incLast = await db.Payments.Where(p => p.PeriodMonth == month.AddMonths(-1)).SumAsync(p => (decimal?)p.Amount) ?? 0;
            debtors = await DebtorsAsync(month, null, null, null);
            var from = month.AddMonths(-5);
            var byMonth = await db.Payments.Where(p => p.PeriodMonth >= from)
                .GroupBy(p => p.PeriodMonth).Select(g => new { g.Key, Sum = g.Sum(p => p.Amount) }).ToListAsync();
            income = Enumerable.Range(0, 6).Select(i => from.AddMonths(i))
                .Select(m => (m.ToString("MMM yy"), byMonth.FirstOrDefault(x => x.Key == m)?.Sum ?? 0)).ToList();
        }

        // Аналітика всієї школи — лише адміністратору; викладачу головна показує його власний розклад
        var byCat = teacherScope is null
            ? (await StudentsByInstrumentAsync(Domain.EnrollmentStatus.Active))
                .GroupBy(r => r.Category).Select(g => (g.Key, g.Sum(r => r.Students))).OrderByDescending(x => x.Item2).ToList()
            : [];

        var moment = now ?? DateTime.Now;
        var dow = DayOf(moment);
        var time = TimeOnly.FromDateTime(moment);
        var lessons = db.Lessons.AsNoTracking().Where(l => teacherScope == null || l.Enrollment!.TeacherId == teacherScope);
        // Лічильник рахує всі заняття, що ще не закінчилися; список обмежено найближчими
        var remaining = (await DashLessonsAsync(lessons.Where(l => l.Day == dow))).Where(l => l.End > time).ToList();

        // Викладач: якщо сьогодні занять більше немає — показуємо наступний день, у який вони є
        byte? nextDay = null;
        List<DashLesson> nextDayLessons = [];
        var weekLessons = 0;
        if (teacherScope is not null)
        {
            weekLessons = await lessons.CountAsync();
            if (remaining.Count == 0 && weekLessons > 0)
            {
                var days = await lessons.Select(l => l.Day).Distinct().ToListAsync();
                for (var k = 1; k <= 7 && nextDay is null; k++)
                {
                    var d = (byte)((dow - 1 + k) % 7 + 1);
                    if (days.Contains(d)) nextDay = d;
                }
                nextDayLessons = await DashLessonsAsync(lessons.Where(l => l.Day == nextDay));
            }
        }

        var events = await db.Events.AsNoTracking().Where(e => e.EventDate >= DateTime.Today)
            .OrderBy(e => e.EventDate).Take(4)
            .Select(e => new { e.Id, e.Title, e.Type, e.EventDate, N = e.Participants.Count }).ToListAsync();

        return new DashboardData(students, active, teachers, incThis, incLast, debtors.Count, debtors.Sum(d => d.Debt), income, byCat,
            remaining.Take(DashboardLessonsShown).ToList(), remaining.Count, events.Select(e => (e.Id, e.Title, e.Type, e.EventDate, e.N)).ToList(),
            dow, nextDay, nextDayLessons.Take(DashboardLessonsShown).ToList(), weekLessons);
    }
}

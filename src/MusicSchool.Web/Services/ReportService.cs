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

public record StudentSearchRow(
    [property: Display(Name = "Id")] int Id,
    [property: Display(Name = "Учень")] string FullName,
    [property: Display(Name = "Вік")] int Age,
    [property: Display(Name = "Телефон батьків")] string Phone,
    [property: Display(Name = "Програми")] string Programs,
    [property: Display(Name = "Борг")] bool HasDebt);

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

public class StudentFilter
{
    public string? Q { get; set; }
    public int? AgeFrom { get; set; }
    public int? AgeTo { get; set; }
    public int? InstrumentId { get; set; }
    public int? TeacherId { get; set; }
    public string? Status { get; set; }
    public bool? HasDebt { get; set; }
}

/// <summary>
/// Інформаційно-пошукові запити. Усі написані через LINQ: EF Core перетворює їх на SQL
/// з JOIN, WHERE, GROUP BY та агрегатними функціями. Параметри фільтрів потрапляють у SQL
/// як параметри (@p0…), тож SQL-ін'єкція неможлива. AsNoTracking: дані лише читаються.
/// Параметр teacherScope обмежує дані викладача лише його учнями (для ролі «Викладач»).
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

    // 6. Успішність: середня оцінка за викладачами й програмами (HAVING COUNT >= minCount)
    public Task<List<PerformanceRow>> PerformanceAsync(DateTime dateFrom, DateTime dateTo, int minCount, int? teacherScope) =>
        (from p in db.EventParticipants.AsNoTracking()
         where p.Grade != null && p.Event!.EventDate >= dateFrom && p.Event.EventDate <= dateTo
               && Domain.EventType.Graded.Contains(p.Event.Type)
         from e in p.Student!.Enrollments
         where e.TeacherId != null && (teacherScope == null || e.TeacherId == teacherScope)
         group p.Grade by new { Teacher = e.Teacher!.FullName, Course = e.Course!.Name } into g
         where g.Count() >= minCount
         orderby g.Average(x => (double)x!.Value) descending
         select new PerformanceRow(g.Key.Teacher, g.Key.Course, g.Count(),
             Math.Round(g.Average(x => (double)x!.Value), 2), g.Min(x => (int)x!.Value), g.Max(x => (int)x!.Value)))
        .ToListAsync();

    // 7. Розширений пошук учнів за кількома критеріями одночасно
    public IQueryable<Student> SearchStudents(StudentFilter f, int? teacherScope)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var month = PaymentService.CurrentMonth;
        var q = db.Students.AsNoTracking();
        if (teacherScope is int ts) q = q.Where(s => s.Enrollments.Any(e => e.TeacherId == ts));
        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var term = f.Q.Trim();
            q = q.Where(s => s.FullName.Contains(term) || s.ParentPhone.Contains(term));
        }
        if (f.AgeFrom is int a) q = q.Where(s => s.BirthDate <= today.AddYears(-a));
        if (f.AgeTo is int b) q = q.Where(s => s.BirthDate > today.AddYears(-(b + 1)));
        if (f.InstrumentId is int i) q = q.Where(s => s.Enrollments.Any(e => e.Course!.InstrumentId == i));
        if (f.TeacherId is int t) q = q.Where(s => s.Enrollments.Any(e => e.TeacherId == t));
        if (!string.IsNullOrEmpty(f.Status)) q = q.Where(s => s.Enrollments.Any(e => e.Status == f.Status));
        if (f.HasDebt is bool debt)
            q = q.Where(s => s.Enrollments.Any(e => e.Status == Domain.EnrollmentStatus.Active && !e.Payments.Any(p => p.PeriodMonth == month)) == debt);
        return q;
    }

    public IQueryable<StudentSearchRow> ProjectStudents(IQueryable<Student> q)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var month = PaymentService.CurrentMonth;
        return q.Select(s => new StudentSearchRow(
            s.Id, s.FullName,
            today.Year - s.BirthDate.Year - (s.BirthDate > today.AddYears(-(today.Year - s.BirthDate.Year)) ? 1 : 0),
            s.ParentPhone,
            string.Join(", ", s.Enrollments.OrderBy(e => e.Course!.Name).Select(e => e.Course!.Name)),
            s.Enrollments.Any(e => e.Status == Domain.EnrollmentStatus.Active && !e.Payments.Any(p => p.PeriodMonth == month))));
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
        List<ScheduleRow> TodayLessons, List<(int Id, string Title, string Type, DateTime Date, int Participants)> UpcomingEvents);

    public async Task<DashboardData> DashboardAsync(int? teacherScope)
    {
        var month = PaymentService.CurrentMonth;
        var students = teacherScope is int ts0
            ? await db.Students.CountAsync(s => s.Enrollments.Any(e => e.TeacherId == ts0))
            : await db.Students.CountAsync();
        var active = await db.Students.CountAsync(s => s.Enrollments.Any(e => e.Status == Domain.EnrollmentStatus.Active
                                                                              && (teacherScope == null || e.TeacherId == teacherScope)));
        var teachers = await db.Teachers.CountAsync();
        var paymentsQ = db.Payments.Where(p => teacherScope == null || p.Enrollment!.TeacherId == teacherScope);
        var incThis = await paymentsQ.Where(p => p.PeriodMonth == month).SumAsync(p => (decimal?)p.Amount) ?? 0;
        var incLast = await paymentsQ.Where(p => p.PeriodMonth == month.AddMonths(-1)).SumAsync(p => (decimal?)p.Amount) ?? 0;
        var debtors = await DebtorsAsync(month, null, null, teacherScope);

        var from = month.AddMonths(-5);
        var byMonth = await paymentsQ.Where(p => p.PeriodMonth >= from)
            .GroupBy(p => p.PeriodMonth).Select(g => new { g.Key, Sum = g.Sum(p => p.Amount) }).ToListAsync();
        var income = Enumerable.Range(0, 6).Select(i => from.AddMonths(i))
            .Select(m => (m.ToString("MMM yy"), byMonth.FirstOrDefault(x => x.Key == m)?.Sum ?? 0)).ToList();

        var byCat = (await StudentsByInstrumentAsync(Domain.EnrollmentStatus.Active))
            .GroupBy(r => r.Category).Select(g => (g.Key, g.Sum(r => r.Students))).OrderByDescending(x => x.Item2).ToList();

        var dow = (int)DateTime.Today.DayOfWeek; if (dow == 0) dow = 7;
        var todayLessons = (await ScheduleAsync(null, null, dow, teacherScope))
            .Where(l => l.End >= TimeOnly.FromDateTime(DateTime.Now)).Take(6).ToList();

        var events = await db.Events.AsNoTracking().Where(e => e.EventDate >= DateTime.Today)
            .OrderBy(e => e.EventDate).Take(4)
            .Select(e => new { e.Id, e.Title, e.Type, e.EventDate, N = e.Participants.Count }).ToListAsync();

        return new DashboardData(students, active, teachers, incThis, incLast, debtors.Count, debtors.Sum(d => d.Debt), income, byCat,
            todayLessons, events.Select(e => (e.Id, e.Title, e.Type, e.EventDate, e.N)).ToList());
    }
}

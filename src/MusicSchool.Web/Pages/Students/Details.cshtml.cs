using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Pages.Students;

/// <summary>
/// Картка учня: програми, розклад, оплати, участь у подіях.
/// Адміністратор бачить усе. Викладач відкриває картку лише за чинним записом до себе
/// («навчається» або «призупинено»; завершений запис доступу не дає — чужий учень дає 403)
/// і бачить тільки свої програми, свої заняття та виступи за своїми записами.
/// Оплат, тарифів, боргу й телефону батьків викладач не отримує: дані не завантажуються взагалі.
/// </summary>
public class DetailsModel(AppDbContext db) : AppPageModel
{
    public Student Student { get; private set; } = null!;
    public int Age { get; private set; }
    /// <summary>true для викладача: сторінка показує урізаний набір полів.</summary>
    public bool Restricted { get; private set; }
    public record EnrollmentVm(int Id, string Course, string Instrument, string? Teacher, DateOnly Start, string Status, decimal? Fee, bool? PaidThisMonth);
    public record LessonVm(byte Day, TimeOnly Start, TimeOnly End, string Room, string Course);
    public record PaymentVm(DateOnly Month, DateOnly Date, string Course, decimal Amount, string Method);
    public record EventVm(int Id, DateTime Date, string Title, string Type, string? Piece, byte? Grade, string? Course);
    public List<EnrollmentVm> Enrollments { get; private set; } = [];
    public List<LessonVm> Lessons { get; private set; } = [];
    public List<PaymentVm> Payments { get; private set; } = [];
    public List<EventVm> Events { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var scope = TeacherScope;
        const string active = Domain.EnrollmentStatus.Active, paused = Domain.EnrollmentStatus.Paused;

        // Записи, які бачить поточний користувач: усі (адміністратор) або чинні записи до викладача
        var visible = db.Enrollments.AsNoTracking().Where(e => e.StudentId == id);
        if (scope is int ts) visible = visible.Where(e => e.TeacherId == ts && (e.Status == active || e.Status == paused));

        var student = await db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (student is null) return NotFound();
        if (scope is not null && !await visible.AnyAsync())
            return Forbid();   // не його учень або запис уже завершено

        Student = student;
        Restricted = scope is not null;
        if (Restricted) Student.ParentPhone = "";   // не передаємо у представлення
        Age = Domain.AgeOn(student.BirthDate, DateOnly.FromDateTime(DateTime.Today));
        var month = PaymentService.CurrentMonth;
        var visibleIds = visible.Select(e => e.Id);

        Enrollments = Restricted
            ? await visible.OrderBy(e => e.Course!.Name)
                .Select(e => new EnrollmentVm(e.Id, e.Course!.Name, e.Course.Instrument!.Name, e.Teacher!.FullName, e.StartDate, e.Status, null, null))
                .ToListAsync()
            : await visible.OrderBy(e => e.Course!.Name)
                .Select(e => new EnrollmentVm(e.Id, e.Course!.Name, e.Course.Instrument!.Name, e.Teacher!.FullName, e.StartDate, e.Status,
                    e.Course.MonthlyFee, e.Payments.Any(p => p.PeriodMonth == month)))
                .ToListAsync();
        Lessons = await db.Lessons.AsNoTracking().Where(l => visibleIds.Contains(l.EnrollmentId))
            .OrderBy(l => l.Day).ThenBy(l => l.StartTime)
            .Select(l => new LessonVm(l.Day, l.StartTime, l.StartTime.AddMinutes(l.DurationMin), l.Classroom!.Number, l.Enrollment!.Course!.Name))
            .ToListAsync();
        if (!Restricted)
            Payments = await db.Payments.AsNoTracking().Where(p => p.Enrollment!.StudentId == id)
                .OrderByDescending(p => p.PeriodMonth).Take(12)
                .Select(p => new PaymentVm(p.PeriodMonth, p.PaymentDate, p.Enrollment!.Course!.Name, p.Amount, p.Method))
                .ToListAsync();
        // Викладач бачить лише виступи за своїми записами
        Events = await db.EventParticipants.AsNoTracking()
            .Where(p => p.StudentId == id && (!Restricted || (p.EnrollmentId != null && visibleIds.Contains(p.EnrollmentId.Value))))
            .OrderByDescending(p => p.Event!.EventDate)
            .Select(p => new EventVm(p.EventId, p.Event!.EventDate, p.Event.Title, p.Event.Type, p.Piece, p.Grade, p.Enrollment!.Course!.Name))
            .ToListAsync();
        return Page();
    }
}

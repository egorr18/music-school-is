using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Pages.Students;

/// <summary>
/// Картка учня: програми, розклад, оплати, участь у подіях.
/// Перевірка володіння: викладач може відкрити лише свого учня; чужий ID в адресі дає 403.
/// </summary>
public class DetailsModel(AppDbContext db) : AppPageModel
{
    public Student Student { get; private set; } = null!;
    public int Age { get; private set; }
    public record EnrollmentVm(int Id, string Course, string Instrument, string? Teacher, DateOnly Start, string Status, decimal Fee, bool PaidThisMonth);
    public record LessonVm(byte Day, TimeOnly Start, TimeOnly End, string Room, string Course);
    public record PaymentVm(DateOnly Month, DateOnly Date, string Course, decimal Amount, string Method);
    public record EventVm(int Id, DateTime Date, string Title, string Type, string? Piece, byte? Grade);
    public List<EnrollmentVm> Enrollments { get; private set; } = [];
    public List<LessonVm> Lessons { get; private set; } = [];
    public List<PaymentVm> Payments { get; private set; } = [];
    public List<EventVm> Events { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var student = await db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (student is null) return NotFound();
        if (TeacherScope is int ts && !await db.Enrollments.AnyAsync(e => e.StudentId == id && e.TeacherId == ts))
            return Forbid();   // чужий учень

        Student = student;
        Age = Domain.AgeOn(student.BirthDate, DateOnly.FromDateTime(DateTime.Today));
        var month = PaymentService.CurrentMonth;

        Enrollments = await db.Enrollments.AsNoTracking().Where(e => e.StudentId == id)
            .OrderBy(e => e.Course!.Name)
            .Select(e => new EnrollmentVm(e.Id, e.Course!.Name, e.Course.Instrument!.Name, e.Teacher!.FullName, e.StartDate, e.Status,
                e.Course.MonthlyFee, e.Payments.Any(p => p.PeriodMonth == month)))
            .ToListAsync();
        Lessons = await db.Lessons.AsNoTracking().Where(l => l.Enrollment!.StudentId == id)
            .OrderBy(l => l.Day).ThenBy(l => l.StartTime)
            .Select(l => new LessonVm(l.Day, l.StartTime, l.StartTime.AddMinutes(l.DurationMin), l.Classroom!.Number, l.Enrollment!.Course!.Name))
            .ToListAsync();
        Payments = await db.Payments.AsNoTracking().Where(p => p.Enrollment!.StudentId == id)
            .OrderByDescending(p => p.PeriodMonth).Take(12)
            .Select(p => new PaymentVm(p.PeriodMonth, p.PaymentDate, p.Enrollment!.Course!.Name, p.Amount, p.Method))
            .ToListAsync();
        Events = await db.EventParticipants.AsNoTracking().Where(p => p.StudentId == id)
            .OrderByDescending(p => p.Event!.EventDate)
            .Select(p => new EventVm(p.EventId, p.Event!.EventDate, p.Event.Title, p.Event.Type, p.Piece, p.Grade))
            .ToListAsync();
        return Page();
    }
}

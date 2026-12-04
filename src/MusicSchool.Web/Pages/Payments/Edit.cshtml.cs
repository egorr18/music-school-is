using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Pages.Payments;

/// <summary>Внесення оплати. Правила (бізнес-правило 5) перевіряє PaymentService, дубль місяця додатково ловить UNIQUE у БД.</summary>
public class EditModel(AppDbContext db, PaymentService payments) : AppPageModel
{
    public record EnrollmentOption(int Id, string Text, decimal Fee);
    public Payment Input { get; set; } = new();
    [BindProperty] public string? Month { get; set; }   // yyyy-MM
    public List<EnrollmentOption> Enrollments { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(int? id, int? enrollmentId, int? studentId)
    {
        if (id is null)
        {
            Input = new() { EnrollmentId = enrollmentId ?? 0, PaymentDate = DateOnly.FromDateTime(DateTime.Today), Method = Domain.PaymentMethods[1] };
            Month = PaymentService.CurrentMonth.ToString("yyyy-MM");
            if (enrollmentId is int eid)
                Input.Amount = await db.Enrollments.Where(e => e.Id == eid).Select(e => e.Course!.MonthlyFee).FirstOrDefaultAsync();
        }
        else
        {
            var p = await db.Payments.FindAsync(id);
            if (p is null) return NotFound();
            Input = p;
            Month = p.PeriodMonth.ToString("yyyy-MM");
        }
        await LoadAsync(studentId);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id)
    {
        var (p, ok) = await SaveFormAsync<Payment>(db, id, null, async x =>
            {
                if (!DateOnly.TryParseExact(Month + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var m))
                    return ["Вкажіть місяць, за який вноситься оплата."];
                x.PeriodMonth = m;
                return await payments.ValidateAsync(x);
            },
            x => x.EnrollmentId, x => x.Amount, x => x.PaymentDate, x => x.Method);
        if (p is null) return NotFound();
        if (!ok) { Input = p; await LoadAsync(null); return Page(); }
        Toast($"Оплату {p.Amount:N0} ₴ за {p.PeriodMonth:MM.yyyy} збережено");
        return RedirectToPage("Index");
    }

    private async Task LoadAsync(int? studentId) =>
        Enrollments = await db.Enrollments.AsNoTracking()
            .Where(e => e.Status != Domain.EnrollmentStatus.Finished || e.Id == Input.EnrollmentId)
            .Where(e => studentId == null || e.StudentId == studentId)
            .OrderBy(e => e.Student!.FullName).ThenBy(e => e.Course!.Name)
            .Select(e => new EnrollmentOption(e.Id, e.Student!.FullName + " — " + e.Course!.Name, e.Course.MonthlyFee))
            .ToListAsync();
}

using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Models;

namespace MusicSchool.Web.Services;

/// <summary>
/// Бізнес-правила оплат:
///  5) оплату приймають лише за записом зі статусом «навчається» або «призупинено»;
///     сума не менша за місячний тариф програми; не більше однієї оплати за той самий місяць для одного запису;
///  9) боржник — учень, у якого за місяць немає оплати за активним записом.
/// </summary>
public class PaymentService(AppDbContext db)
{
    public static DateOnly MonthStart(DateOnly d) => new(d.Year, d.Month, 1);
    public static DateOnly CurrentMonth => MonthStart(DateOnly.FromDateTime(DateTime.Today));

    public async Task<List<string>> ValidateAsync(Payment p)
    {
        var problems = new List<string>();
        p.PeriodMonth = MonthStart(p.PeriodMonth);
        if (p.Amount <= 0) problems.Add("Сума оплати має бути більшою за нуль.");
        if (!Domain.PaymentMethods.Contains(p.Method)) problems.Add("Оберіть спосіб оплати.");
        if (p.PaymentDate > DateOnly.FromDateTime(DateTime.Today)) problems.Add("Дата оплати не може бути в майбутньому.");

        var enrollment = await db.Enrollments.AsNoTracking().Include(e => e.Course).FirstOrDefaultAsync(e => e.Id == p.EnrollmentId);
        if (enrollment is null)
        {
            problems.Add("Оберіть запис (учень — програма).");
            return problems;
        }
        if (enrollment.Status == Domain.EnrollmentStatus.Finished)
            problems.Add("Учень завершив навчання за цією програмою: оплата не приймається.");
        // Школа приймає одну оплату на місяць, тому вона має покривати тариф повністю:
        // інакше 1 грн за програму за 1 000 грн позначила б місяць оплаченим і прибрала учня з боржників
        if (enrollment.Course is not null && p.Amount < enrollment.Course.MonthlyFee)
            problems.Add($"Оплата за місяць має покривати тариф програми: не менше {enrollment.Course.MonthlyFee:N0} грн.");
        if (p.PeriodMonth < MonthStart(enrollment.StartDate))
            problems.Add($"Навчання за цим записом почалося {enrollment.StartDate:dd.MM.yyyy}: оплата за раніший місяць неможлива.");

        var duplicate = await db.Payments.AnyAsync(x => x.EnrollmentId == p.EnrollmentId && x.PeriodMonth == p.PeriodMonth && x.Id != p.Id);
        if (duplicate) problems.Add($"За {p.PeriodMonth:MM.yyyy} оплату за цим записом уже внесено.");
        return problems;
    }

    /// <summary>Активні записи без оплати за вказаний місяць (основа звіту «Боржники»).</summary>
    public IQueryable<Enrollment> UnpaidEnrollments(DateOnly month)
    {
        month = MonthStart(month);
        var monthEnd = month.AddMonths(1).AddDays(-1);
        return db.Enrollments.Where(e =>
            e.Status == Domain.EnrollmentStatus.Active &&
            e.StartDate <= monthEnd &&
            !e.Payments.Any(p => p.PeriodMonth == month));
    }
}

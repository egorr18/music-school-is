using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Pages.Payments;

/// <summary>Журнал оплат: фільтр за учнем, місяцем, способом оплати і програмою; підсумок за вибіркою.</summary>
public class IndexModel(AppDbContext db, DeleteImpactService impacts) : AppPageModel
{
    public record Row(int Id, int StudentId, string Student, string Course, DateOnly Month, DateOnly Date, decimal Amount, string Method);
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public string? Month { get; set; }   // формат yyyy-MM (input type=month)
    [BindProperty(SupportsGet = true)] public string? Method { get; set; }
    [BindProperty(SupportsGet = true)] public int? CourseId { get; set; }
    public PagedList<Row> List { get; private set; } = null!;
    public decimal Total { get; private set; }
    public SelectList Courses { get; private set; } = null!;

    public async Task OnGetAsync()
    {
        DateOnly? month = DateOnly.TryParseExact(Month + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var m) ? m : null;
        var q = db.Payments.AsNoTracking()
            .Where(p => Q == null || p.Enrollment!.Student!.FullName.Contains(Q))
            .Where(p => month == null || p.PeriodMonth == month)
            .Where(p => Method == null || p.Method == Method)
            .Where(p => CourseId == null || p.Enrollment!.CourseId == CourseId);
        Total = await q.SumAsync(p => (decimal?)p.Amount) ?? 0;
        q = Sort switch
        {
            "student" => q.SortBy(p => p.Enrollment!.Student!.FullName, Desc),
            "amount" => q.SortBy(p => p.Amount, !Desc),
            "date" => q.SortBy(p => p.PaymentDate, !Desc),
            _ => Sort == "month" ? q.SortBy(p => p.PeriodMonth, Desc) : q.OrderByDescending(p => p.PeriodMonth).ThenByDescending(p => p.PaymentDate)
        };
        List = await q.Select(p => new Row(p.Id, p.Enrollment!.StudentId, p.Enrollment.Student!.FullName, p.Enrollment.Course!.Name,
                p.PeriodMonth, p.PaymentDate, p.Amount, p.Method))
            .ToPagedAsync(PageNo, 20);
        Courses = Options(await db.Courses.AsNoTracking().OrderBy(c => c.Name).ToListAsync(), c => c.Id, c => c.Name, CourseId);
    }

    public Task<IActionResult> OnGetDeleteInfoAsync(int id) => DeleteInfoAsync(impacts, "payment", id);
    public Task<IActionResult> OnPostDeleteAsync(int id) => DeleteAsync<Payment>(db, id, "Оплату видалено");
}

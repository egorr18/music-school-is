using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Pages.Reports;

/// <summary>Запит 2. Боржники за місяць із сумою боргу (бізнес-правило 9). Лише для адміністратора (фінанси й телефони батьків).</summary>
public class DebtorsModel(AppDbContext db, ReportService reports) : ReportPageModel<DebtorRow>
{
    [BindProperty(SupportsGet = true)] public string? Month { get; set; }
    [BindProperty(SupportsGet = true)] public int? DepartmentId { get; set; }
    [BindProperty(SupportsGet = true)] public int? CourseId { get; set; }
    public SelectList Departments { get; private set; } = null!;
    public SelectList Courses { get; private set; } = null!;
    public DateOnly SelectedMonth => DateOnly.TryParseExact(Month + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var m) ? m : PaymentService.CurrentMonth;
    protected override string FileName => "borzhnyky";

    protected override Task<List<DebtorRow>> LoadAsync()
    {
        var q = reports.DebtorsQuery(SelectedMonth, DepartmentId, CourseId, null);
        Sql = q.ToQueryString();
        return q.ToListAsync();
    }

    protected override async Task LoadFiltersAsync()
    {
        Departments = Options(await db.Departments.AsNoTracking().OrderBy(d => d.Name).ToListAsync(), d => d.Id, d => d.Name, DepartmentId);
        Courses = Options(await db.Courses.AsNoTracking().OrderBy(c => c.Name).ToListAsync(), c => c.Id, c => c.Name, CourseId);
    }
}

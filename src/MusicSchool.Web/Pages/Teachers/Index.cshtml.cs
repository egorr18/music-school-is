using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Pages.Teachers;

/// <summary>Викладачі: пошук за ПІБ/телефоном, фільтр за відділом і ставкою; кількість учнів і годин на тиждень.</summary>
public class IndexModel(AppDbContext db, DeleteImpactService impacts) : AppPageModel
{
    public record Row(int Id, string FullName, string Phone, string? Email, string? Department, decimal Salary, int Students, int Minutes);
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public int? DepartmentId { get; set; }
    [BindProperty(SupportsGet = true)] public decimal? SalaryFrom { get; set; }
    public PagedList<Row> List { get; private set; } = null!;
    public SelectList Departments { get; private set; } = null!;

    public async Task OnGetAsync()
    {
        var q = db.Teachers.AsNoTracking()
            .Where(t => Q == null || t.FullName.Contains(Q) || t.Phone.Contains(Q) || (t.Email != null && t.Email.Contains(Q)))
            .Where(t => DepartmentId == null || t.DepartmentId == DepartmentId)
            .Where(t => SalaryFrom == null || t.Salary >= SalaryFrom);
        q = Sort switch
        {
            "department" => q.SortBy(t => t.Department!.Name, Desc),
            "salary" => q.SortBy(t => t.Salary, !Desc),
            "hours" => q.SortBy(t => t.Enrollments.SelectMany(e => e.Lessons).Sum(l => l.DurationMin), !Desc),
            _ => q.SortBy(t => t.FullName, Desc)
        };
        List = await q.Select(t => new Row(t.Id, t.FullName, t.Phone, t.Email, t.Department!.Name, t.Salary,
                t.Enrollments.Where(e => e.Status == Domain.EnrollmentStatus.Active).Select(e => e.StudentId).Distinct().Count(),
                t.Enrollments.SelectMany(e => e.Lessons).Sum(l => l.DurationMin)))
            .ToPagedAsync(PageNo);
        Departments = Options(await db.Departments.AsNoTracking().OrderBy(d => d.Name).ToListAsync(), d => d.Id, d => d.Name, DepartmentId);
    }

    public Task<IActionResult> OnGetDeleteInfoAsync(int id) => DeleteInfoAsync(impacts, "teacher", id);
    public Task<IActionResult> OnPostDeleteAsync(int id) => DeleteAsync<Teacher>(db, id, "Викладача видалено, його записи учнів залишились без викладача");
}

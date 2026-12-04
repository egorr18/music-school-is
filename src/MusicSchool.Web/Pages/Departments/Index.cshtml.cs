using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Pages.Departments;

/// <summary>Довідник відділів школи з кількістю викладачів та учнів.</summary>
public class IndexModel(AppDbContext db, DeleteImpactService impacts) : AppPageModel
{
    public record Row(int Id, string Name, int Teachers, int Students);
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    public PagedList<Row> List { get; private set; } = null!;

    public async Task OnGetAsync()
    {
        var q = db.Departments.AsNoTracking().Where(d => Q == null || d.Name.Contains(Q));
        q = Sort switch
        {
            "teachers" => q.SortBy(d => d.Teachers.Count, !Desc),
            _ => q.SortBy(d => d.Name, Desc)
        };
        List = await q.Select(d => new Row(d.Id, d.Name, d.Teachers.Count,
                d.Teachers.SelectMany(t => t.Enrollments).Where(e => e.Status == Domain.EnrollmentStatus.Active).Select(e => e.StudentId).Distinct().Count()))
            .ToPagedAsync(PageNo);
    }

    public Task<IActionResult> OnGetDeleteInfoAsync(int id) => DeleteInfoAsync(impacts, "department", id);
    public Task<IActionResult> OnPostDeleteAsync(int id) => DeleteAsync<Department>(db, id, "Відділ видалено");
}

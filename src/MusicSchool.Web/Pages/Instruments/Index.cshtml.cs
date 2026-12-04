using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Pages.Instruments;

/// <summary>Довідник інструментів: фільтр за назвою, категорією та потребою у фортепіано.</summary>
public class IndexModel(AppDbContext db, DeleteImpactService impacts) : AppPageModel
{
    public record Row(int Id, string Name, string Category, bool RequiresPiano, int Courses, int Students);
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public string? Category { get; set; }
    [BindProperty(SupportsGet = true)] public bool? Piano { get; set; }
    public PagedList<Row> List { get; private set; } = null!;

    public async Task OnGetAsync()
    {
        var q = db.Instruments.AsNoTracking()
            .Where(i => Q == null || i.Name.Contains(Q))
            .Where(i => Category == null || i.Category == Category)
            .Where(i => Piano == null || i.RequiresPiano == Piano);
        q = Sort switch
        {
            "category" => q.SortBy(i => i.Category, Desc),
            "courses" => q.SortBy(i => i.Courses.Count, !Desc),
            _ => q.SortBy(i => i.Name, Desc)
        };
        List = await q.Select(i => new Row(i.Id, i.Name, i.Category, i.RequiresPiano, i.Courses.Count,
                i.Courses.SelectMany(c => c.Enrollments).Where(e => e.Status == Domain.EnrollmentStatus.Active).Select(e => e.StudentId).Distinct().Count()))
            .ToPagedAsync(PageNo);
    }

    public Task<IActionResult> OnGetDeleteInfoAsync(int id) => DeleteInfoAsync(impacts, "instrument", id);
    public Task<IActionResult> OnPostDeleteAsync(int id) => DeleteAsync<Instrument>(db, id, "Інструмент видалено");
}

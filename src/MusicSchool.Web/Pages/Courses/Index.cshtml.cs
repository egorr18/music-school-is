using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Pages.Courses;

/// <summary>Навчальні програми: фільтр за назвою, інструментом, категорією та діапазоном вартості.</summary>
public class IndexModel(AppDbContext db, DeleteImpactService impacts) : AppPageModel
{
    public record Row(int Id, string Name, string Instrument, string Category, int Years, decimal Fee, int Active);
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public int? InstrumentId { get; set; }
    [BindProperty(SupportsGet = true)] public string? Category { get; set; }
    [BindProperty(SupportsGet = true)] public decimal? FeeMax { get; set; }
    public PagedList<Row> List { get; private set; } = null!;
    public SelectList Instruments { get; private set; } = null!;

    public async Task OnGetAsync()
    {
        var q = db.Courses.AsNoTracking()
            .Where(c => Q == null || c.Name.Contains(Q))
            .Where(c => InstrumentId == null || c.InstrumentId == InstrumentId)
            .Where(c => Category == null || c.Instrument!.Category == Category)
            .Where(c => FeeMax == null || c.MonthlyFee <= FeeMax);
        q = Sort switch
        {
            "instrument" => q.SortBy(c => c.Instrument!.Name, Desc),
            "fee" => q.SortBy(c => c.MonthlyFee, Desc),
            "years" => q.SortBy(c => c.DurationYears, Desc),
            "active" => q.SortBy(c => c.Enrollments.Count(e => e.Status == Domain.EnrollmentStatus.Active), !Desc),
            _ => q.SortBy(c => c.Name, Desc)
        };
        List = await q.Select(c => new Row(c.Id, c.Name, c.Instrument!.Name, c.Instrument.Category, c.DurationYears, c.MonthlyFee,
                c.Enrollments.Count(e => e.Status == Domain.EnrollmentStatus.Active)))
            .ToPagedAsync(PageNo);
        Instruments = Options(await db.Instruments.AsNoTracking().OrderBy(i => i.Name).ToListAsync(), i => i.Id, i => i.Name, InstrumentId);
    }

    public Task<IActionResult> OnGetDeleteInfoAsync(int id) => DeleteInfoAsync(impacts, "course", id);
    public Task<IActionResult> OnPostDeleteAsync(int id) => DeleteAsync<Course>(db, id, "Програму видалено");
}

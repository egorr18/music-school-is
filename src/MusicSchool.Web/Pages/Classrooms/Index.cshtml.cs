using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Pages.Classrooms;

/// <summary>Аудиторії: фільтр за номером, наявністю фортепіано та мінімальною місткістю; навантаження за тиждень.</summary>
public class IndexModel(AppDbContext db, DeleteImpactService impacts) : AppPageModel
{
    public record Row(int Id, string Number, int Capacity, bool HasPiano, int Lessons, int Minutes);
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public bool? Piano { get; set; }
    [BindProperty(SupportsGet = true)] public int? MinCapacity { get; set; }
    public PagedList<Row> List { get; private set; } = null!;

    public async Task OnGetAsync()
    {
        var q = db.Classrooms.AsNoTracking()
            .Where(c => Q == null || c.Number.Contains(Q))
            .Where(c => Piano == null || c.HasPiano == Piano)
            .Where(c => MinCapacity == null || c.Capacity >= MinCapacity);
        q = Sort switch
        {
            "capacity" => q.SortBy(c => c.Capacity, !Desc),
            "load" => q.SortBy(c => c.Lessons.Sum(l => l.DurationMin), !Desc),
            _ => q.SortBy(c => c.Number, Desc)
        };
        List = await q.Select(c => new Row(c.Id, c.Number, c.Capacity, c.HasPiano, c.Lessons.Count, c.Lessons.Sum(l => l.DurationMin)))
            .ToPagedAsync(PageNo);
    }

    public Task<IActionResult> OnGetDeleteInfoAsync(int id) => DeleteInfoAsync(impacts, "classroom", id);
    public Task<IActionResult> OnPostDeleteAsync(int id) => DeleteAsync<Classroom>(db, id, "Аудиторію видалено");
}

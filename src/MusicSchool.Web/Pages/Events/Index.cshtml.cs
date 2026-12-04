using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Pages.Events;

/// <summary>Концерти, іспити, конкурси: фільтр за назвою, типом і періодом.</summary>
public class IndexModel(AppDbContext db, DeleteImpactService impacts) : AppPageModel
{
    public record Row(int Id, string Title, string Type, DateTime Date, string? Room, int Participants, double? AvgGrade);
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public string? Type { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? To { get; set; }
    public PagedList<Row> List { get; private set; } = null!;

    public async Task OnGetAsync()
    {
        DateTime? from = From?.ToDateTime(TimeOnly.MinValue), to = To?.ToDateTime(TimeOnly.MaxValue);
        var q = db.Events.AsNoTracking()
            .Where(e => Q == null || e.Title.Contains(Q))
            .Where(e => Type == null || e.Type == Type)
            .Where(e => from == null || e.EventDate >= from)
            .Where(e => to == null || e.EventDate <= to);
        q = Sort switch
        {
            "title" => q.SortBy(e => e.Title, Desc),
            "type" => q.SortBy(e => e.Type, Desc),
            "participants" => q.SortBy(e => e.Participants.Count, !Desc),
            _ => q.SortBy(e => e.EventDate, !Desc)
        };
        List = await q.Select(e => new Row(e.Id, e.Title, e.Type, e.EventDate, e.Classroom!.Number, e.Participants.Count,
                e.Participants.Average(p => (double?)p.Grade)))
            .ToPagedAsync(PageNo);
    }

    public async Task<IActionResult> OnGetDeleteInfoAsync(int id) =>
        User.IsAdmin() ? await DeleteInfoAsync(impacts, "event", id) : Forbid();

    public async Task<IActionResult> OnPostDeleteAsync(int id) =>
        User.IsAdmin() ? await DeleteAsync<SchoolEvent>(db, id, "Подію видалено") : Forbid();
}

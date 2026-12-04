using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;

namespace MusicSchool.Web.Pages.Events;

public class EditModel(AppDbContext db) : AppPageModel
{
    public SchoolEvent Input { get; set; } = new() { EventDate = DateTime.Today.AddDays(14).AddHours(17) };
    public SelectList Rooms { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id is not null)
        {
            var e = await db.Events.FindAsync(id);
            if (e is null) return NotFound();
            Input = e;
        }
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id)
    {
        var (e, ok) = await SaveFormAsync<SchoolEvent>(db, id, null, RulesAsync, x => x.Title, x => x.Type, x => x.EventDate, x => x.ClassroomId);
        if (e is null) return NotFound();
        if (!ok) { Input = e; await LoadAsync(); return Page(); }
        Toast(id is null ? $"Подію «{e.Title}» створено" : "Зміни збережено");
        return RedirectToPage("Details", new { id = e.Id });
    }

    /// <summary>Бізнес-правило 7: якщо подія стала концертом, наявні оцінки не можуть залишитись.</summary>
    private async Task<List<string>> RulesAsync(SchoolEvent e)
    {
        var problems = new List<string>();
        if (!Domain.EventType.All.Contains(e.Type)) problems.Add("Оберіть тип події.");
        if (e.Id != 0 && !Domain.EventType.Graded.Contains(e.Type) &&
            await db.EventParticipants.AnyAsync(p => p.EventId == e.Id && p.Grade != null))
            problems.Add("У події є оцінки. Концерт не оцінюється: спочатку приберіть оцінки або залиште тип «іспит» чи «конкурс».");
        return problems;
    }

    private async Task LoadAsync() =>
        Rooms = Options(await db.Classrooms.AsNoTracking().OrderBy(c => c.Number).ToListAsync(), c => c.Id, c => $"{c.Number} ({c.Capacity} місць)");
}

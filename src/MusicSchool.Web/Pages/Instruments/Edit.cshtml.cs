using Microsoft.AspNetCore.Mvc;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;

namespace MusicSchool.Web.Pages.Instruments;

public class EditModel(AppDbContext db) : AppPageModel
{
    public Instrument Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id is null) return Page();
        var i = await db.Instruments.FindAsync(id);
        if (i is null) return NotFound();
        Input = i;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id)
    {
        var (i, ok) = await SaveFormAsync<Instrument>(db, id, null,
            x => Task.FromResult(Domain.InstrumentCategories.Contains(x.Category) ? new List<string>() : ["Оберіть категорію зі списку"]),
            x => x.Name, x => x.Category, x => x.RequiresPiano);
        if (i is null) return NotFound();
        if (!ok) { Input = i; return Page(); }
        Toast(id is null ? $"Інструмент «{i.Name}» додано" : "Зміни збережено");
        return RedirectToPage("Index");
    }
}

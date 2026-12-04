using Microsoft.AspNetCore.Mvc;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;

namespace MusicSchool.Web.Pages.Classrooms;

public class EditModel(AppDbContext db) : AppPageModel
{
    public Classroom Input { get; set; } = new() { Capacity = 2 };

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id is null) return Page();
        var c = await db.Classrooms.FindAsync(id);
        if (c is null) return NotFound();
        Input = c;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id)
    {
        var (c, ok) = await SaveFormAsync<Classroom>(db, id, null, null, x => x.Number, x => x.Capacity, x => x.HasPiano);
        if (c is null) return NotFound();
        if (!ok) { Input = c; return Page(); }
        Toast(id is null ? $"Аудиторію {c.Number} додано" : "Зміни збережено");
        return RedirectToPage("Index");
    }
}

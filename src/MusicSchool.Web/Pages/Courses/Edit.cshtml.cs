using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;

namespace MusicSchool.Web.Pages.Courses;

public class EditModel(AppDbContext db) : AppPageModel
{
    public Course Input { get; set; } = new() { DurationYears = 7, MonthlyFee = 900 };
    public SelectList Instruments { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id is not null)
        {
            var c = await db.Courses.FindAsync(id);
            if (c is null) return NotFound();
            Input = c;
        }
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id)
    {
        var (c, ok) = await SaveFormAsync<Course>(db, id, null, null, x => x.Name, x => x.InstrumentId, x => x.DurationYears, x => x.MonthlyFee);
        if (c is null) return NotFound();
        if (!ok) { Input = c; await LoadAsync(); return Page(); }
        Toast(id is null ? $"Програму «{c.Name}» додано" : "Зміни збережено");
        return RedirectToPage("Index");
    }

    private async Task LoadAsync() =>
        Instruments = Options(await db.Instruments.AsNoTracking().OrderBy(i => i.Name).ToListAsync(), i => i.Id, i => $"{i.Name} ({i.Category})");
}

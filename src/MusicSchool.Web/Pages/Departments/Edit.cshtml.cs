using Microsoft.AspNetCore.Mvc;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;

namespace MusicSchool.Web.Pages.Departments;

public class EditModel(AppDbContext db) : AppPageModel
{
    public Department Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id is null) return Page();
        var d = await db.Departments.FindAsync(id);
        if (d is null) return NotFound();
        Input = d;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id)
    {
        var (d, ok) = await SaveFormAsync<Department>(db, id, null, null, x => x.Name);
        if (d is null) return NotFound();
        if (!ok) { Input = d; return Page(); }
        Toast(id is null ? $"Відділ «{d.Name}» додано" : "Зміни збережено");
        return RedirectToPage("Index");
    }
}

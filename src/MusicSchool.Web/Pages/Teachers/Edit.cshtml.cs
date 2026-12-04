using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;

namespace MusicSchool.Web.Pages.Teachers;

/// <summary>Форма викладача. RowVersion захищає від затирання чужих змін (оптимістичне блокування).</summary>
public class EditModel(AppDbContext db) : AppPageModel
{
    public Teacher Input { get; set; } = new() { Phone = "+380", Salary = 12000 };
    [BindProperty] public string? RowVersion { get; set; }
    public SelectList Departments { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id is null) Input.HireDate = DateOnly.FromDateTime(DateTime.Today);
        else
        {
            var t = await db.Teachers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (t is null) return NotFound();
            Input = t;
            RowVersion = Convert.ToBase64String(t.RowVersion);
        }
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id)
    {
        var (t, ok) = await SaveFormAsync<Teacher>(db, id, RowVersion,
            x => Task.FromResult(x.HireDate > DateOnly.FromDateTime(DateTime.Today) ? new List<string> { "Дата прийому не може бути в майбутньому" } : []),
            x => x.FullName, x => x.Phone, x => x.Email, x => x.HireDate, x => x.Salary, x => x.DepartmentId);
        if (t is null) return NotFound();
        if (!ok) { Input = t; await LoadAsync(); return Page(); }
        Toast(id is null ? $"Викладача «{t.FullName}» додано" : "Зміни збережено");
        return RedirectToPage("Index");
    }

    private async Task LoadAsync() =>
        Departments = Options(await db.Departments.AsNoTracking().OrderBy(d => d.Name).ToListAsync(), d => d.Id, d => d.Name);
}

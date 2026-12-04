using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;

namespace MusicSchool.Web.Pages.Students;

/// <summary>Додавання / редагування учня (лише адміністратор — див. Program.cs).</summary>
public class EditModel(AppDbContext db) : AppPageModel
{
    public Student Input { get; set; } = new();
    [BindProperty] public string? RowVersion { get; set; }

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id is null)
        {
            Input = new() { EnrollmentDate = DateOnly.FromDateTime(DateTime.Today), ParentPhone = "+380" };
            return Page();
        }
        var s = await db.Students.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (s is null) return NotFound();
        Input = s;
        RowVersion = Convert.ToBase64String(s.RowVersion);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id)
    {
        var (s, ok) = await SaveFormAsync<Student>(db, id, RowVersion, null,
            x => x.FullName, x => x.BirthDate, x => x.ParentPhone, x => x.EnrollmentDate);
        if (s is null) return NotFound();
        if (!ok) { Input = s; return Page(); }
        Toast(id is null ? $"Учня «{s.FullName}» додано" : "Зміни збережено");
        return RedirectToPage("Details", new { id = s.Id });
    }
}

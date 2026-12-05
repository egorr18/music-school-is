using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;

namespace MusicSchool.Web.Pages;

/// <summary>Глобальний пошук учнів і викладачів (у шапці). Викладач шукає лише серед своїх учнів.</summary>
public class SearchModel(AppDbContext db) : AppPageModel
{
    public record Hit(string Kind, string Title, string Subtitle, string Url, string Icon);

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    public List<Hit> Hits { get; private set; } = [];

    public async Task OnGetAsync() => Hits = await FindAsync(30);

    public async Task<IActionResult> OnGetSuggestAsync()
    {
        Hits = await FindAsync(7);
        return Partial("_SearchSuggest", this);
    }

    private async Task<List<Hit>> FindAsync(int take)
    {
        var term = (Q ?? "").Trim();
        if (term.Length < 2) return [];
        var scope = TeacherScope;
        const string active = Domain.EnrollmentStatus.Active, paused = Domain.EnrollmentStatus.Paused;
        // Викладач шукає лише за ПІБ серед учнів зі своїми чинними записами й бачить тільки свої програми
        var students = scope is int ts
            ? await db.Students.AsNoTracking()
                .Where(s => s.FullName.Contains(term) && s.Enrollments.Any(e => e.TeacherId == ts && (e.Status == active || e.Status == paused)))
                .OrderBy(s => s.FullName).Take(take)
                .Select(s => new { s.Id, s.FullName, Courses = string.Join(", ", s.Enrollments
                    .Where(e => e.TeacherId == ts && (e.Status == active || e.Status == paused)).Select(e => e.Course!.Name)) })
                .ToListAsync()
            : await db.Students.AsNoTracking()
                .Where(s => s.FullName.Contains(term) || s.ParentPhone.Contains(term))
                .OrderBy(s => s.FullName).Take(take)
                .Select(s => new { s.Id, s.FullName, Courses = string.Join(", ", s.Enrollments.Select(e => e.Course!.Name)) })
                .ToListAsync();
        var hits = students.Select(s => new Hit("Учень", s.FullName, s.Courses, $"/Students/Details?id={s.Id}", "bi-person")).ToList();
        if (User.IsAdmin())
        {
            var teachers = await db.Teachers.AsNoTracking()
                .Where(t => t.FullName.Contains(term) || t.Phone.Contains(term))
                .OrderBy(t => t.FullName).Take(take)
                .Select(t => new { t.Id, t.FullName, Dep = t.Department!.Name })
                .ToListAsync();
            hits.AddRange(teachers.Select(t => new Hit("Викладач", t.FullName, t.Dep ?? "", $"/Teachers/Edit?id={t.Id}", "bi-person-badge")));
        }
        return hits;
    }
}

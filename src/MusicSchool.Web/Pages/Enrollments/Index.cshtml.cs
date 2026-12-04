using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Pages.Enrollments;

/// <summary>Записи учнів на програми (зв'язок M:N «учень — програма» з викладачем і статусом).</summary>
public class IndexModel(AppDbContext db, DeleteImpactService impacts) : AppPageModel
{
    public record Row(int Id, int StudentId, string Student, string Course, string? Teacher, DateOnly Start, string Status, int Lessons, bool Paid);
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public int? CourseId { get; set; }
    [BindProperty(SupportsGet = true)] public int? TeacherId { get; set; }
    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    public PagedList<Row> List { get; private set; } = null!;
    public SelectList Courses { get; private set; } = null!;
    public SelectList Teachers { get; private set; } = null!;

    public async Task OnGetAsync()
    {
        var month = PaymentService.CurrentMonth;
        var q = db.Enrollments.AsNoTracking()
            .Where(e => Q == null || e.Student!.FullName.Contains(Q))
            .Where(e => CourseId == null || e.CourseId == CourseId)
            .Where(e => TeacherId == null || e.TeacherId == TeacherId)
            .Where(e => Status == null || e.Status == Status);
        q = Sort switch
        {
            "course" => q.SortBy(e => e.Course!.Name, Desc),
            "teacher" => q.SortBy(e => e.Teacher!.FullName, Desc),
            "start" => q.SortBy(e => e.StartDate, !Desc),
            "status" => q.SortBy(e => e.Status, Desc),
            _ => q.SortBy(e => e.Student!.FullName, Desc)
        };
        List = await q.Select(e => new Row(e.Id, e.StudentId, e.Student!.FullName, e.Course!.Name, e.Teacher!.FullName, e.StartDate, e.Status,
                e.Lessons.Count, e.Payments.Any(p => p.PeriodMonth == month)))
            .ToPagedAsync(PageNo);
        Courses = Options(await db.Courses.AsNoTracking().OrderBy(c => c.Name).ToListAsync(), c => c.Id, c => c.Name, CourseId);
        Teachers = Options(await db.Teachers.AsNoTracking().OrderBy(t => t.FullName).ToListAsync(), t => t.Id, t => t.FullName, TeacherId);
    }

    public Task<IActionResult> OnGetDeleteInfoAsync(int id) => DeleteInfoAsync(impacts, "enrollment", id);
    public Task<IActionResult> OnPostDeleteAsync(int id) => DeleteAsync<Enrollment>(db, id, "Запис видалено");
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Pages.Lessons;

/// <summary>
/// Тижневий розклад: сітка за днями або таблиця з пагінацією. Фільтри: викладач, аудиторія, день, учень.
/// Викладач бачить лише власні заняття.
/// </summary>
public class IndexModel(AppDbContext db, DeleteImpactService impacts) : AppPageModel
{
    public record Row(int Id, byte Day, TimeOnly Start, int Duration, string Room, int StudentId, string Student, string Course, string? Teacher)
    {
        public TimeOnly End => Start.AddMinutes(Duration);
    }
    [BindProperty(SupportsGet = true)] public int? TeacherId { get; set; }
    [BindProperty(SupportsGet = true)] public int? ClassroomId { get; set; }
    [BindProperty(SupportsGet = true)] public byte? Day { get; set; }
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public string? View { get; set; }   // null = сітка, "table" = таблиця
    public List<Row> Week { get; private set; } = [];
    public PagedList<Row>? Table { get; private set; }
    public SelectList Teachers { get; private set; } = null!;
    public SelectList Rooms { get; private set; } = null!;

    public async Task OnGetAsync()
    {
        var scope = TeacherScope;
        var q = db.Lessons.AsNoTracking()
            .Where(l => scope == null || l.Enrollment!.TeacherId == scope)
            .Where(l => TeacherId == null || l.Enrollment!.TeacherId == TeacherId)
            .Where(l => ClassroomId == null || l.ClassroomId == ClassroomId)
            .Where(l => Day == null || l.Day == Day)
            .Where(l => Q == null || l.Enrollment!.Student!.FullName.Contains(Q));
        var rows = (View == "table"
                ? Sort switch
                {
                    "room" => q.SortBy(l => l.Classroom!.Number, Desc),
                    "student" => q.SortBy(l => l.Enrollment!.Student!.FullName, Desc),
                    "teacher" => q.SortBy(l => l.Enrollment!.Teacher!.FullName, Desc),
                    _ => Desc ? q.OrderByDescending(l => l.Day).ThenByDescending(l => l.StartTime) : q.OrderBy(l => l.Day).ThenBy(l => l.StartTime)
                }
                : q.OrderBy(l => l.Day).ThenBy(l => l.StartTime))
            .Select(l => new Row(l.Id, l.Day, l.StartTime, l.DurationMin, l.Classroom!.Number, l.Enrollment!.StudentId,
                l.Enrollment.Student!.FullName, l.Enrollment.Course!.Name, l.Enrollment.Teacher!.FullName));
        if (View == "table") Table = await rows.ToPagedAsync(PageNo, 20);
        else Week = await rows.ToListAsync();

        Teachers = Options(await db.Teachers.AsNoTracking().OrderBy(t => t.FullName).ToListAsync(), t => t.Id, t => t.FullName, TeacherId);
        Rooms = Options(await db.Classrooms.AsNoTracking().OrderBy(c => c.Number).ToListAsync(), c => c.Id, c => c.HasPiano ? $"{c.Number} (фортепіано)" : c.Number, ClassroomId);
    }

    public async Task<IActionResult> OnGetDeleteInfoAsync(int id) =>
        User.IsAdmin() ? await DeleteInfoAsync(impacts, "lesson", id) : Forbid();

    public async Task<IActionResult> OnPostDeleteAsync(int id) =>
        User.IsAdmin() ? await DeleteAsync<Lesson>(db, id, "Заняття видалено з розкладу") : Forbid();
}

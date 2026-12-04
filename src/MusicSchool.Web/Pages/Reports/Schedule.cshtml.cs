using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Pages.Reports;

/// <summary>Запит 1. Розклад викладача або аудиторії на тиждень.</summary>
public class ScheduleModel(AppDbContext db, ReportService reports) : ReportPageModel<ScheduleRow>
{
    [BindProperty(SupportsGet = true)] public int? TeacherId { get; set; }
    [BindProperty(SupportsGet = true)] public int? ClassroomId { get; set; }
    [BindProperty(SupportsGet = true)] public int? Day { get; set; }
    public SelectList Teachers { get; private set; } = null!;
    public SelectList Rooms { get; private set; } = null!;
    protected override string FileName => "rozklad";
    protected override Task<List<ScheduleRow>> LoadAsync() => reports.ScheduleAsync(TeacherId, ClassroomId, Day, TeacherScope);
    protected override async Task LoadFiltersAsync()
    {
        Teachers = Options(await db.Teachers.AsNoTracking().OrderBy(t => t.FullName).ToListAsync(), t => t.Id, t => t.FullName, TeacherId);
        Rooms = Options(await db.Classrooms.AsNoTracking().OrderBy(c => c.Number).ToListAsync(), c => c.Id, c => c.Number, ClassroomId);
    }
}

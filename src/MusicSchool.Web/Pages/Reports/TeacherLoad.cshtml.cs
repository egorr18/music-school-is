using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Pages.Reports;

/// <summary>Запит 4. Навантаження викладачів: годин на тиждень і орієнтовна вартість години (лише адміністратор).</summary>
public class TeacherLoadModel(AppDbContext db, ReportService reports) : ReportPageModel<TeacherLoadRow>
{
    [BindProperty(SupportsGet = true)] public int? DepartmentId { get; set; }
    [BindProperty(SupportsGet = true)] public string? Order { get; set; }
    public SelectList Departments { get; private set; } = null!;
    protected override string FileName => "navantazhennia";
    protected override Task<List<TeacherLoadRow>> LoadAsync() => reports.TeacherLoadAsync(DepartmentId, Order != "name");
    protected override async Task LoadFiltersAsync() =>
        Departments = Options(await db.Departments.AsNoTracking().OrderBy(d => d.Name).ToListAsync(), d => d.Id, d => d.Name, DepartmentId);
}

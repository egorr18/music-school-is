using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Pages.Students;

/// <summary>
/// Список учнів з пошуком за кількома критеріями одночасно (запит 7): ПІБ/телефон, вік від–до,
/// інструмент, викладач, статус навчання, наявність боргу. Викладач бачить лише учнів зі своїми чинними
/// записами, без телефону батьків і фінансів — і в таблиці, і в CSV.
/// </summary>
public class IndexModel(AppDbContext db, ReportService reports, DeleteImpactService impacts) : AppPageModel
{
    [BindProperty(SupportsGet = true)] public StudentFilter F { get; set; } = new();
    public PagedList<StudentSearchRow> List { get; private set; } = null!;
    public SelectList Instruments { get; private set; } = null!;
    public SelectList Teachers { get; private set; } = null!;

    public async Task OnGetAsync()
    {
        var scope = TeacherScope;
        var q = reports.SearchStudents(F, scope);
        // Сортування виконується в БД до проєкції, потім Skip/Take — у пам'ять потрапляє одна сторінка
        q = Sort switch
        {
            "age" => q.SortBy(s => s.BirthDate, !Desc),
            "phone" when scope is null => q.SortBy(s => s.ParentPhone, Desc),
            _ => q.SortBy(s => s.FullName, Desc)
        };
        List = await reports.ProjectStudents(q, scope).ToPagedAsync(PageNo);
        Instruments = Options(await db.Instruments.AsNoTracking().OrderBy(i => i.Name).ToListAsync(), i => i.Id, i => i.Name);
        Teachers = Options(await db.Teachers.AsNoTracking().OrderBy(t => t.FullName).ToListAsync(), t => t.Id, t => t.FullName);
    }

    /// <summary>Експорт результатів пошуку (запит 7) у CSV з тими самими фільтрами.</summary>
    public async Task<IActionResult> OnGetCsvAsync()
    {
        var scope = TeacherScope;
        var rows = await reports.ProjectStudents(reports.SearchStudents(F, scope).OrderBy(s => s.FullName), scope).ToListAsync();
        var file = $"uchni-{DateTime.Today:yyyy-MM-dd}.csv";
        // Для викладача — окремий набір колонок: без телефону батьків і боргу
        return scope is null
            ? File(Csv.Build(rows), "text/csv; charset=utf-8", file)
            : File(Csv.Build(rows.Select(r => new TeacherStudentRow(r.Id, r.FullName, r.Age, r.Programs)).ToList()), "text/csv; charset=utf-8", file);
    }

    public async Task<IActionResult> OnGetDeleteInfoAsync(int id) =>
        User.IsAdmin() ? await DeleteInfoAsync(impacts, "student", id) : Forbid();

    public async Task<IActionResult> OnPostDeleteAsync(int id) =>
        User.IsAdmin() ? await DeleteAsync<Student>(db, id, "Учня видалено") : Forbid();
}

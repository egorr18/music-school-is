using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Pages;

/// <summary>Дашборд: ключові показники, графіки, заняття на сьогодні, найближчі події.</summary>
public class IndexModel(ReportService reports) : AppPageModel
{
    public ReportService.DashboardData Data { get; private set; } = null!;

    public async Task OnGetAsync() => Data = await reports.DashboardAsync(TeacherScope);
}

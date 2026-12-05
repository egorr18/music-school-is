using Microsoft.AspNetCore.Mvc;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Pages.Reports;

/// <summary>Запит 6. Успішність: середня оцінка за викладачами й програмами (HAVING COUNT ≥ мінімуму). Кожна оцінка належить одній програмі — запису, за яким учень виступав.</summary>
public class PerformanceModel(ReportService reports) : ReportPageModel<PerformanceRow>
{
    [BindProperty(SupportsGet = true)] public DateOnly? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? To { get; set; }
    [BindProperty(SupportsGet = true)] public int MinCount { get; set; } = 1;
    public DateOnly DateFrom => From ?? DateOnly.FromDateTime(DateTime.Today.AddYears(-1));
    public DateOnly DateTo => To ?? DateOnly.FromDateTime(DateTime.Today.AddMonths(3));
    protected override string FileName => "uspishnist";
    /// <summary>Оцінки без програми за період (лише для адміністратора): потребують ручної звірки на сторінці події.</summary>
    public int Unlinked { get; private set; }

    protected override async Task<List<PerformanceRow>> LoadAsync()
    {
        DateTime from = DateFrom.ToDateTime(TimeOnly.MinValue), to = DateTo.ToDateTime(TimeOnly.MaxValue);
        if (User.IsAdmin()) Unlinked = await reports.UnlinkedGradesAsync(from, to);
        return await reports.PerformanceAsync(from, to, Math.Max(1, MinCount), TeacherScope);
    }
}

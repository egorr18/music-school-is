using Microsoft.AspNetCore.Mvc;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Pages.Reports;

/// <summary>Запит 6. Успішність: середня оцінка за викладачами й програмами (HAVING COUNT ≥ мінімуму).</summary>
public class PerformanceModel(ReportService reports) : ReportPageModel<PerformanceRow>
{
    [BindProperty(SupportsGet = true)] public DateOnly? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? To { get; set; }
    [BindProperty(SupportsGet = true)] public int MinCount { get; set; } = 1;
    public DateOnly DateFrom => From ?? DateOnly.FromDateTime(DateTime.Today.AddYears(-1));
    public DateOnly DateTo => To ?? DateOnly.FromDateTime(DateTime.Today.AddMonths(3));
    protected override string FileName => "uspishnist";
    protected override Task<List<PerformanceRow>> LoadAsync() =>
        reports.PerformanceAsync(DateFrom.ToDateTime(TimeOnly.MinValue), DateTo.ToDateTime(TimeOnly.MaxValue), Math.Max(1, MinCount), TeacherScope);
}

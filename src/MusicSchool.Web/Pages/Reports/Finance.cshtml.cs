using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Pages.Reports;

/// <summary>Запит 5. Фінансовий звіт: надходження за період за програмами та способами оплати (лише адміністратор).</summary>
public class FinanceModel(ReportService reports) : ReportPageModel<FinanceRow>
{
    [BindProperty(SupportsGet = true)] public DateOnly? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? To { get; set; }
    [BindProperty(SupportsGet = true)] public string? Method { get; set; }
    public DateOnly DateFrom => From ?? PaymentService.CurrentMonth.AddMonths(-5);
    public DateOnly DateTo => To ?? DateOnly.FromDateTime(DateTime.Today);
    protected override string FileName => "finansy";

    protected override Task<List<FinanceRow>> LoadAsync()
    {
        var q = reports.FinanceQuery(DateFrom, DateTo, Method);
        Sql = q.ToQueryString();
        return q.ToListAsync();
    }
}

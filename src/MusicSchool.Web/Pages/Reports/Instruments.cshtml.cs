using Microsoft.AspNetCore.Mvc;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Pages.Reports;

/// <summary>Запит 3. Кількість учнів за інструментами та категоріями.</summary>
public class InstrumentsModel(ReportService reports) : ReportPageModel<InstrumentStatRow>
{
    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    protected override string FileName => "uchni-za-instrumentamy";
    protected override Task<List<InstrumentStatRow>> LoadAsync() => reports.StudentsByInstrumentAsync(Status);
}

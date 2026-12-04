using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Pages.Reports;

/// <summary>Запит 8. Завантаженість аудиторій за днями тижня (% від 12-годинного робочого дня).</summary>
public class RoomsModel(ReportService reports) : ReportPageModel<RoomLoadRow>
{
    protected override string FileName => "zavantazhenist-audytorii";
    protected override Task<List<RoomLoadRow>> LoadAsync() => reports.RoomLoadAsync();
}

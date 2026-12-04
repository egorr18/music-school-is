namespace MusicSchool.Web.ViewModels;

/// <summary>Критерії розширеного пошуку учнів (запит 7). Усі можна поєднувати одночасно.</summary>
public class StudentFilter
{
    public string? Q { get; set; }
    public int? AgeFrom { get; set; }
    public int? AgeTo { get; set; }
    public int? InstrumentId { get; set; }
    public int? TeacherId { get; set; }
    public string? Status { get; set; }
    public bool? HasDebt { get; set; }
}

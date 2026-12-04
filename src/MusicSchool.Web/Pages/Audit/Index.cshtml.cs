using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;

namespace MusicSchool.Web.Pages.Audit;

/// <summary>
/// Журнал змін (лише адміністратор): хто, що і коли змінив, з порівнянням «було → стало».
/// Записи створює AppDbContext.SaveChangesAsync для кожного додавання, зміни чи видалення.
/// </summary>
public class IndexModel(AppDbContext db) : AppPageModel
{
    public static readonly Dictionary<string, string> EntityNames = new()
    {
        ["Student"] = "Учень", ["Teacher"] = "Викладач", ["Department"] = "Відділ", ["Instrument"] = "Інструмент",
        ["Course"] = "Програма", ["Classroom"] = "Аудиторія", ["Enrollment"] = "Запис", ["Lesson"] = "Заняття",
        ["Payment"] = "Оплата", ["SchoolEvent"] = "Подія", ["EventParticipant"] = "Учасник події"
    };
    public static readonly Dictionary<string, string> ActionNames = new() { ["Create"] = "додано", ["Update"] = "змінено", ["Delete"] = "видалено" };

    public record Change(string Field, string? Before, string? After);
    public record Row(long Id, DateTime At, string User, string Action, string Entity, string EntityId, List<Change> Changes);

    [BindProperty(SupportsGet = true)] public string? UserName { get; set; }
    [BindProperty(SupportsGet = true)] public string? Entity { get; set; }
    [BindProperty(SupportsGet = true)] public string? Act { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? To { get; set; }
    public PagedList<Row> List { get; private set; } = null!;
    public List<string> Users { get; private set; } = [];

    public async Task OnGetAsync()
    {
        DateTime? from = From?.ToDateTime(TimeOnly.MinValue).ToUniversalTime(), to = To?.ToDateTime(TimeOnly.MaxValue).ToUniversalTime();
        var q = db.AuditLogs.AsNoTracking()
            .Where(a => UserName == null || a.UserName == UserName)
            .Where(a => Entity == null || a.EntityName == Entity)
            .Where(a => Act == null || a.Action == Act)
            .Where(a => from == null || a.CreatedAt >= from)
            .Where(a => to == null || a.CreatedAt <= to)
            .OrderByDescending(a => a.Id);
        var page = await q.ToPagedAsync(PageNo, 25);
        List = new PagedList<Row>
        {
            Page = page.Page, PageSize = page.PageSize, Total = page.Total,
            Items = page.Items.Select(a => new Row(a.Id, a.CreatedAt.ToLocalTime(), a.UserName, a.Action, a.EntityName, a.EntityId, Parse(a.ChangesJson))).ToList()
        };
        Users = await db.AuditLogs.AsNoTracking().Select(a => a.UserName).Distinct().OrderBy(u => u).ToListAsync();
    }

    /// <summary>JSON {"Поле": {"before": …, "after": …}} → список змін для таблиці «було → стало».</summary>
    private static List<Change> Parse(string? json)
    {
        if (string.IsNullOrEmpty(json)) return [];
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.EnumerateObject().Select(p => new Change(p.Name,
                p.Value.TryGetProperty("before", out var b) ? Show(b) : null,
                p.Value.TryGetProperty("after", out var a) ? Show(a) : null)).ToList();
        }
        catch (JsonException) { return []; }
    }

    private static string? Show(JsonElement e) => e.ValueKind switch
    {
        JsonValueKind.Null => "—",
        JsonValueKind.True => "так",
        JsonValueKind.False => "ні",
        JsonValueKind.String => e.GetString(),
        _ => e.GetRawText()
    };
}

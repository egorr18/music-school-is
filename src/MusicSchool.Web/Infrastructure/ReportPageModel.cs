using Microsoft.AspNetCore.Mvc;

namespace MusicSchool.Web.Infrastructure;

/// <summary>
/// Основа сторінок звітів: однаковий запит для таблиці й експорту в CSV
/// (handler «Csv» бере ті самі фільтри з адреси, тож файл збігається з тим, що на екрані).
/// </summary>
public abstract class ReportPageModel<T> : AppPageModel
{
    public List<T> Rows { get; private set; } = [];
    /// <summary>SQL, який згенерував EF Core для запиту (показується для демонстрації).</summary>
    public string? Sql { get; protected set; }
    protected abstract string FileName { get; }
    protected abstract Task<List<T>> LoadAsync();
    protected virtual Task LoadFiltersAsync() => Task.CompletedTask;

    public async Task OnGetAsync()
    {
        Rows = await LoadAsync();
        await LoadFiltersAsync();
    }

    public async Task<IActionResult> OnGetCsvAsync() =>
        File(Csv.Build(await LoadAsync()), "text/csv; charset=utf-8", $"{FileName}-{DateTime.Today:yyyy-MM-dd}.csv");
}

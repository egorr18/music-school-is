using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;

namespace MusicSchool.Web.Infrastructure;

/// <summary>Сторінка результатів. Skip/Take виконуються в БД, тож у пам'ять потрапляє лише одна сторінка.</summary>
public class PagedList<T>
{
    public required IReadOnlyList<T> Items { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int Total { get; init; }
    public int Pages => Math.Max(1, (int)Math.Ceiling(Total / (double)PageSize));
    public bool HasPrev => Page > 1;
    public bool HasNext => Page < Pages;
}

public static class QueryableExtensions
{
    public static async Task<PagedList<T>> ToPagedAsync<T>(this IQueryable<T> q, int page, int pageSize = 15)
    {
        var total = await q.CountAsync();
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, pages);
        var items = await q.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedList<T> { Items = items, Page = page, PageSize = pageSize, Total = total };
    }

    /// <summary>Сортування за ключем, обраним у таблиці (клік по заголовку колонки).</summary>
    public static IQueryable<T> SortBy<T, TKey>(this IQueryable<T> q, System.Linq.Expressions.Expression<Func<T, TKey>> key, bool desc) =>
        desc ? q.OrderByDescending(key) : q.OrderBy(key);
}

/// <summary>Експорт результатів звітів у CSV (відкривається в Excel, кодування UTF-8 з BOM).</summary>
public static class Csv
{
    public static byte[] Build<T>(IEnumerable<T> rows)
    {
        var props = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(';', props.Select(p => Escape(p.GetCustomAttribute<DisplayAttribute>()?.Name ?? p.Name))));
        foreach (var r in rows)
            sb.AppendLine(string.Join(';', props.Select(p => Escape(Format(p.GetValue(r))))));
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }

    /// <summary>Значення для показу в таблиці та CSV (однакове форматування).</summary>
    public static string Format(object? v) => v switch
    {
        null => "",
        decimal d => d.ToString("0.##", CultureInfo.GetCultureInfo("uk-UA")),
        double d => d.ToString("0.##", CultureInfo.GetCultureInfo("uk-UA")),
        DateOnly d => d.ToString("dd.MM.yyyy"),
        DateTime d => d.ToString("dd.MM.yyyy HH:mm"),
        TimeOnly t => t.ToString("HH:mm"),
        bool b => b ? "так" : "ні",
        _ => v.ToString() ?? ""
    };

    private static string Escape(string s)
    {
        // Захист від CSV-ін'єкцій у Excel: значення, що починаються з = + - @, екрануємо
        if (s.Length > 0 && "=+-@".Contains(s[0]) && !decimal.TryParse(s, out _)) s = "'" + s;
        return s.Contains(';') || s.Contains('"') || s.Contains('\n') ? $"\"{s.Replace("\"", "\"\"")}\"" : s;
    }
}

/// <summary>Ім'я поточного користувача для журналу змін.</summary>
public class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public string? UserName => accessor.HttpContext?.User.Identity?.Name;
}

public static class ClaimsExtensions
{
    public const string TeacherIdClaim = "teacher_id";

    /// <summary>Id викладача, прив'язаного до облікового запису (null для адміністратора).</summary>
    public static int? TeacherId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(TeacherIdClaim), out var id) ? id : null;

    public static bool IsAdmin(this ClaimsPrincipal user) => user.IsInRole(Models.Domain.Roles.Admin);
}

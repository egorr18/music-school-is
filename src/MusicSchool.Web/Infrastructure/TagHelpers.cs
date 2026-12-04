using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace MusicSchool.Web.Infrastructure;

/// <summary>Будує адресу поточної сторінки зі зміненими параметрами запиту (фільтри зберігаються).</summary>
public static class QueryUrl
{
    public static string With(HttpRequest req, params (string Key, string? Value)[] changes)
    {
        var qs = req.Query.ToDictionary(k => k.Key, v => v.Value.ToString(), StringComparer.OrdinalIgnoreCase);
        foreach (var (k, v) in changes)
        {
            if (string.IsNullOrEmpty(v)) qs.Remove(k);
            else qs[k] = v;
        }
        qs.Remove("handler");
        var qb = new QueryBuilder(qs.Where(p => !string.IsNullOrEmpty(p.Value)).Select(p => new KeyValuePair<string, string>(p.Key, p.Value)));
        return req.Path + qb.ToQueryString();
    }
}

/// <summary>
/// Заголовок колонки з сортуванням: &lt;th sort-key="name"&gt;ПІБ&lt;/th&gt;.
/// Клік змінює порядок (за зростанням / за спаданням), сторінка повертається на першу.
/// </summary>
[HtmlTargetElement("th", Attributes = "sort-key")]
public class SortHeaderTagHelper : TagHelper
{
    [HtmlAttributeName("sort-key")] public string Key { get; set; } = "";
    [ViewContext, HtmlAttributeNotBound] public ViewContext ViewContext { get; set; } = null!;

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var req = ViewContext.HttpContext.Request;
        var current = req.Query["sort"].ToString();
        var desc = req.Query["desc"].ToString() == "true";
        var active = string.Equals(current, Key, StringComparison.OrdinalIgnoreCase);
        var nextDesc = active && !desc;
        var url = QueryUrl.With(req, ("sort", Key), ("desc", nextDesc ? "true" : null), ("p", null));
        var label = (await output.GetChildContentAsync()).GetContent();
        var icon = active ? (desc ? "bi-sort-down" : "bi-sort-up") : "bi-arrow-down-up opacity-25";
        output.Attributes.SetAttribute("aria-sort", active ? (desc ? "descending" : "ascending") : "none");
        output.Content.SetHtmlContent($"<a href=\"{System.Net.WebUtility.HtmlEncode(url)}\">{label}<i class=\"bi {icon}\" aria-hidden=\"true\"></i></a>");
    }
}

/// <summary>Бейдж статусу запису на програму.</summary>
[HtmlTargetElement("status-badge")]
public class StatusBadgeTagHelper : TagHelper
{
    public string? Value { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;   // <status-badge /> теж рендериться як <span>…</span>
        var css = Value switch
        {
            Models.Domain.EnrollmentStatus.Active => "badge-active",
            Models.Domain.EnrollmentStatus.Paused => "badge-paused",
            _ => "badge-done"
        };
        output.Attributes.SetAttribute("class", $"badge badge-soft {css}");
        output.Content.SetContent(Value ?? "");
    }
}

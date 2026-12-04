using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Infrastructure;

/// <summary>
/// Спільна основа сторінок: повідомлення (toast), безпечне збереження з перекладом помилок БД,
/// параметри сортування й пагінації, обмеження даних для викладача.
/// </summary>
public abstract class AppPageModel : PageModel
{
    [BindProperty(SupportsGet = true, Name = "sort")] public string? Sort { get; set; }
    [BindProperty(SupportsGet = true, Name = "desc")] public bool Desc { get; set; }
    [BindProperty(SupportsGet = true, Name = "p")] public int PageNo { get; set; } = 1;

    /// <summary>Id викладача, якщо зайшов викладач; null для адміністратора (бачить усе).</summary>
    protected int? TeacherScope => User.IsAdmin() ? null : (User.TeacherId() ?? -1);

    protected void Toast(string text, string kind = "success")
    {
        TempData["Toast"] = text;
        TempData["ToastKind"] = kind;
    }

    /// <summary>
    /// Зберігає зміни. Помилки обмежень БД (UNIQUE, CHECK, FK, конкурентне редагування)
    /// перетворює на повідомлення у формі замість падіння сторінки.
    /// </summary>
    protected async Task<bool> TrySaveAsync(AppDbContext db)
    {
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex)
        {
            ModelState.AddModelError(string.Empty, DbErrorTranslator.Translate(ex));
            return false;
        }
    }

    /// <summary>Встановлює версію рядка, яку бачив користувач, щоб EF Core виявив чужі зміни.</summary>
    protected static void SetOriginalRowVersion<T>(AppDbContext db, T entity, string? rowVersion) where T : class
    {
        if (string.IsNullOrEmpty(rowVersion)) return;
        db.Entry(entity).Property("RowVersion").OriginalValue = Convert.FromBase64String(rowVersion);
    }

    /// <summary>
    /// Спільний сценарій збереження форми (створення або редагування):
    /// 1) новий об'єкт або завантаження наявного з БД;
    /// 2) TryUpdateModelAsync лише з ДОЗВОЛЕНИМИ полями (захист від over-posting: зайві поля з форми ігноруються);
    /// 3) валідація атрибутів і бізнес-правил із сервісів;
    /// 4) збереження з перекладом помилок БД і перевіркою RowVersion (оптимістичне блокування).
    /// </summary>
    protected async Task<(T? Entity, bool Ok)> SaveFormAsync<T>(AppDbContext db, int? id, string? rowVersion,
        Func<T, Task<List<string>>>? rules, params System.Linq.Expressions.Expression<Func<T, object?>>[] fields) where T : class, new()
    {
        T? entity;
        if (id is null or 0)
        {
            entity = new T();
            db.Add(entity);
        }
        else
        {
            entity = await db.Set<T>().FindAsync(id);
            if (entity is null) return (null, false);
            if (db.Entry(entity).Metadata.FindProperty("RowVersion") is not null)
                SetOriginalRowVersion(db, entity, rowVersion);
        }

        var ok = await TryUpdateModelAsync(entity, "Input", fields);
        if (!ok)
        {
            var log = HttpContext.RequestServices.GetRequiredService<ILogger<AppPageModel>>();
            foreach (var (key, entry) in ModelState.Where(e => e.Value!.Errors.Count > 0))
                log.LogInformation("Валідація {Key}: {Errors}", key, string.Join("; ", entry!.Errors.Select(e => e.ErrorMessage)));
        }
        if (ok && rules is not null)
            foreach (var problem in await rules(entity))
            {
                ModelState.AddModelError(string.Empty, problem);
                ok = false;
            }
        if (ok) ok = await TrySaveAsync(db);
        return (entity, ok);
    }

    /// <summary>Вміст модального вікна підтвердження видалення.</summary>
    protected async Task<IActionResult> DeleteInfoAsync(DeleteImpactService impacts, string entity, int id)
    {
        var impact = await impacts.GetAsync(entity, id);
        if (impact is null) return NotFound();
        return Partial("_DeleteConfirm", new DeleteConfirmVm(impact, Url.Page(null, "Delete", new { id })!));
    }

    /// <summary>Видалення з обробкою помилок; повертає на список із тими самими фільтрами.</summary>
    protected async Task<IActionResult> DeleteAsync<T>(AppDbContext db, int id, string okText) where T : class
    {
        var entity = await db.Set<T>().FindAsync(id);
        if (entity is null) return NotFound();
        db.Remove(entity);
        try
        {
            await db.SaveChangesAsync();
            Toast(okText);
        }
        catch (DbUpdateException ex)
        {
            Toast(DbErrorTranslator.Translate(ex), "danger");
        }
        var referer = Request.Headers.Referer.ToString();
        return Uri.TryCreate(referer, UriKind.Absolute, out var u) && u.Host == Request.Host.Host
            ? LocalRedirect(u.PathAndQuery)
            : RedirectToPage("Index");
    }

    protected static SelectList Options<T>(IEnumerable<T> items, Func<T, object> value, Func<T, string> text, object? selected = null) =>
        new(items.Select(i => new { Value = value(i), Text = text(i) }), "Value", "Text", selected);
}

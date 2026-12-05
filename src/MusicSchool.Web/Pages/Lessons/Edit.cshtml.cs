using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Pages.Lessons;

/// <summary>
/// Форма заняття з перевіркою конфліктів «наживо»: після кожної зміни поля htmx викликає OnGetCheck,
/// а ScheduleService повертає перелік перетинів (аудиторія, викладач, учень, фортепіано).
/// Ті самі перевірки повторюються під час збереження, тож обійти їх через підроблений запит не вийде,
/// а блокування розкладу не дає двом користувачам одночасно зберегти заняття з перетином.
/// </summary>
public class EditModel(AppDbContext db, ScheduleService schedule) : AppPageModel
{
    public Lesson Input { get; set; } = new() { Day = 1, StartTime = new(15, 0), DurationMin = 45 };
    [BindProperty] public string? RowVersion { get; set; }
    public SelectList Enrollments { get; private set; } = null!;
    public SelectList Rooms { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int? id, int? enrollmentId)
    {
        if (id is null) Input.EnrollmentId = enrollmentId ?? 0;
        else
        {
            var l = await db.Lessons.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (l is null) return NotFound();
            Input = l;
            RowVersion = Convert.ToBase64String(l.RowVersion);
        }
        await LoadAsync();
        return Page();
    }

    /// <summary>Жива перевірка конфліктів (htmx): повертає фрагмент зі списком проблем.</summary>
    public async Task<IActionResult> OnGetCheckAsync([Bind(Prefix = "Input")] Lesson input, int? id)
    {
        input.Id = id ?? 0;
        if (input.EnrollmentId == 0 || input.ClassroomId == 0)
            return Partial("_Conflicts", new List<string>());
        var problems = await schedule.CheckAsync(input);
        return Partial("_Conflicts", problems.Count == 0 ? null : problems);
    }

    public async Task<IActionResult> OnPostAsync(int? id)
    {
        // Перевірка конфліктів і запис — в одній транзакції під спільним блокуванням розкладу (ScheduleService)
        Lesson? l = null; var ok = false;
        var locked = await schedule.InScheduleLockAsync(async () =>
        {
            (l, ok) = await SaveFormAsync<Lesson>(db, id, RowVersion, schedule.CheckAsync,
                x => x.EnrollmentId, x => x.ClassroomId, x => x.Day, x => x.StartTime, x => x.DurationMin);
            return ok;
        });
        if (!locked)
        {
            ModelState.AddModelError(string.Empty, "Розклад зараз змінює інший користувач. Спробуйте ще раз за кілька секунд.");
            await LoadAsync();
            return Page();
        }
        if (l is null) return NotFound();
        if (!ok) { Input = l; await LoadAsync(); return Page(); }
        Toast($"Заняття збережено: {Domain.DayNames[l.Day]}, {l.StartTime:HH\\:mm}");
        return RedirectToPage("Index");
    }

    private async Task LoadAsync()
    {
        var list = await db.Enrollments.AsNoTracking()
            .Where(e => e.Status == Domain.EnrollmentStatus.Active || e.Id == Input.EnrollmentId)
            .OrderBy(e => e.Student!.FullName)
            .Select(e => new { e.Id, Text = e.Student!.FullName + " — " + e.Course!.Name + (e.Teacher != null ? " (" + e.Teacher.FullName + ")" : "") })
            .ToListAsync();
        Enrollments = Options(list, e => e.Id, e => e.Text);
        Rooms = Options(await db.Classrooms.AsNoTracking().OrderBy(c => c.Number).ToListAsync(), c => c.Id,
            c => c.HasPiano ? $"{c.Number} — фортепіано, {c.Capacity} місць" : $"{c.Number} — {c.Capacity} місць");
    }
}

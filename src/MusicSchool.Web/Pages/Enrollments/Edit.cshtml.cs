using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Pages.Enrollments;

/// <summary>
/// Запис учня на програму. Бізнес-правило 4: один учень не може бути записаний на ту саму програму двічі
/// (UNIQUE у БД + дружнє повідомлення з DbErrorTranslator).
/// </summary>
public class EditModel(AppDbContext db, ScheduleService schedule) : AppPageModel
{
    public Enrollment Input { get; set; } = new();
    public SelectList Students { get; private set; } = null!;
    public SelectList Courses { get; private set; } = null!;
    public SelectList Teachers { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int? id, int? studentId)
    {
        if (id is null)
            Input = new() { StudentId = studentId ?? 0, StartDate = DateOnly.FromDateTime(DateTime.Today), Status = Domain.EnrollmentStatus.Active };
        else
        {
            var e = await db.Enrollments.FindAsync(id);
            if (e is null) return NotFound();
            Input = e;
        }
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id)
    {
        // Учня в наявному записі змінити не можна: на пару (Id, StudentId) посилаються участі в подіях,
        // а оплати й оцінки належать саме цьому учню. Для іншого учня створюється новий запис.
        Enrollment? e = null; var ok = false;
        var locked = await schedule.InScheduleLockAsync(async () =>
        {
            (e, ok) = id is null or 0
                ? await SaveFormAsync<Enrollment>(db, id, null, RulesAsync,
                    x => x.StudentId, x => x.CourseId, x => x.TeacherId, x => x.StartDate, x => x.Status)
                : await SaveFormAsync<Enrollment>(db, id, null, RulesAsync,
                    x => x.CourseId, x => x.TeacherId, x => x.StartDate, x => x.Status);
            return ok;
        });
        if (!locked)
        {
            ModelState.AddModelError(string.Empty, "Розклад зараз змінює інший користувач. Спробуйте ще раз за кілька секунд.");
            await LoadAsync();
            return Page();
        }
        if (e is null) return NotFound();
        if (!ok) { Input = e; await LoadAsync(); return Page(); }
        Toast(id is null ? "Учня записано на програму" : "Зміни збережено");
        return RedirectToPage("/Students/Details", new { id = e.StudentId });
    }

    private async Task<List<string>> RulesAsync(Enrollment e)
    {
        var problems = new List<string>();
        if (!Domain.EnrollmentStatus.All.Contains(e.Status)) problems.Add("Оберіть статус зі списку.");
        var student = await db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Id == e.StudentId);
        if (student is not null && e.StartDate < student.EnrollmentDate)
            problems.Add($"Дата початку не може бути раніше вступу учня до школи ({student.EnrollmentDate:dd.MM.yyyy}).");
        // Новий викладач/програма/статус не повинні створити конфлікти із уже запланованими заняттями запису
        problems.AddRange(await schedule.CheckEnrollmentChangeAsync(e));
        return problems;
    }

    private async Task LoadAsync()
    {
        Students = Options(await db.Students.AsNoTracking().OrderBy(s => s.FullName).ToListAsync(), s => s.Id, s => s.FullName);
        Courses = Options(await db.Courses.AsNoTracking().Include(c => c.Instrument).OrderBy(c => c.Name).ToListAsync(), c => c.Id, c => $"{c.Name} — {c.MonthlyFee:N0} ₴/міс");
        Teachers = Options(await db.Teachers.AsNoTracking().Include(t => t.Department).OrderBy(t => t.FullName).ToListAsync(), t => t.Id,
            t => t.Department is null ? t.FullName : $"{t.FullName} ({t.Department.Name})");
    }
}

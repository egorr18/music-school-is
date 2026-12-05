using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;
using MusicSchool.Web.Services;

namespace MusicSchool.Web.Pages.Events;

/// <summary>
/// Подія з учасниками. Кожна участь прив'язана до конкретного навчального запису (програма + викладач),
/// тому оцінку може виставити лише викладач цього запису, а у звіті успішності вона належить одній програмі.
/// Адміністратор додає/прибирає учасників, звіряє старі участі без програми й оцінює всіх.
/// Викладач бачить і оцінює лише учасників за своїми чинними записами; список фільтрується в БД
/// до формування сторінки, і та сама перевірка повторюється під час збереження.
/// Бізнес-правило 7: оцінка 1–12 і лише для подій типу «іспит» або «конкурс».
/// </summary>
public class DetailsModel(AppDbContext db) : AppPageModel
{
    public record ParticipantVm(int Id, int StudentId, string Student, string? Course, string? Teacher, string? Piece, byte? Grade,
        bool NeedsReconcile, SelectList? ReconcileOptions);
    public SchoolEvent Event { get; private set; } = null!;
    public bool Graded => Domain.EventType.Graded.Contains(Event.Type);
    public List<ParticipantVm> Participants { get; private set; } = [];
    /// <summary>Скільки учасників усього (викладач бачить лише своїх).</summary>
    public int TotalParticipants { get; private set; }
    public SelectList Candidates { get; private set; } = null!;
    [BindProperty] public int NewEnrollmentId { get; set; }
    [BindProperty] public string? NewPiece { get; set; }
    [BindProperty] public Dictionary<int, byte?> Grades { get; set; } = [];

    public async Task<IActionResult> OnGetAsync(int id) => await LoadAsync(id) ? Page() : NotFound();

    public async Task<IActionResult> OnPostGradesAsync(int id)
    {
        var ev = await db.Events.FindAsync(id);
        if (ev is null) return NotFound();
        // Бізнес-правило 7 (EventRules): лише іспит/конкурс і оцінка 1–12
        var problem = Grades.Values.Select(g => EventRules.GradeProblem(ev.Type, g)).FirstOrDefault(p => p is not null);
        if (problem is not null)
        {
            Toast(problem, "danger");
            return RedirectToPage(new { id });
        }
        // Лише ті учасники, яких поточний користувач має право оцінювати (перевірка в БД, не з форми)
        var participants = await VisibleParticipants(id).ToListAsync();
        var changed = 0;
        foreach (var p in participants)
            if (Grades.TryGetValue(p.Id, out var g) && p.Grade != g) { p.Grade = g; changed++; }
        var skipped = Grades.Keys.Except(participants.Select(p => p.Id)).Any();   // спроба оцінити чужого учня
        if (!await TrySaveAsync(db))
            Toast(ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage, "danger");
        else if (skipped)
            Toast($"Збережено оцінок: {changed}. Інші пропущено: ви можете оцінювати лише учнів за своїми записами", "warning");
        else
            Toast(changed == 0 ? "Змін немає" : $"Збережено оцінок: {changed}");
        return RedirectToPage(new { id });
    }

    /// <summary>Додати учасника: адміністратор обирає запис (учень — програма — викладач), учень визначається записом.</summary>
    public async Task<IActionResult> OnPostAddAsync(int id)
    {
        if (!User.IsAdmin()) return Forbid();
        if (!await db.Events.AnyAsync(e => e.Id == id)) return NotFound();
        var enrollment = await db.Enrollments.AsNoTracking().FirstOrDefaultAsync(e => e.Id == NewEnrollmentId);
        if (enrollment is null) { Toast("Оберіть учня та програму", "danger"); return RedirectToPage(new { id }); }
        var piece = string.IsNullOrWhiteSpace(NewPiece) ? null : NewPiece.Trim()[..Math.Min(150, NewPiece.Trim().Length)];
        db.EventParticipants.Add(new EventParticipant { EventId = id, StudentId = enrollment.StudentId, EnrollmentId = enrollment.Id, Piece = piece });
        Toast(await TrySaveAsync(db) ? "Учасника додано" : ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage,
            ModelState.IsValid ? "success" : "danger");
        return RedirectToPage(new { id });
    }

    /// <summary>Ручна звірка: адміністратор вказує, за якою програмою виступав учень (стара участь без запису).</summary>
    public async Task<IActionResult> OnPostLinkAsync(int id, int participantId, int enrollmentId)
    {
        if (!User.IsAdmin()) return Forbid();
        var p = await db.EventParticipants.FirstOrDefaultAsync(x => x.Id == participantId && x.EventId == id);
        if (p is null) return NotFound();
        // Запис має належати цьому ж учню (те саме гарантує складений FK у БД)
        if (!await db.Enrollments.AnyAsync(e => e.Id == enrollmentId && e.StudentId == p.StudentId))
        {
            Toast("Оберіть програму цього учня", "danger");
            return RedirectToPage(new { id });
        }
        p.EnrollmentId = enrollmentId;
        Toast(await TrySaveAsync(db) ? "Програму для участі вказано" : ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage,
            ModelState.IsValid ? "success" : "danger");
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostRemoveAsync(int id, int participantId)
    {
        if (!User.IsAdmin()) return Forbid();
        var p = await db.EventParticipants.FirstOrDefaultAsync(x => x.Id == participantId && x.EventId == id);
        if (p is null) return NotFound();
        db.Remove(p);
        await db.SaveChangesAsync();
        Toast("Учасника прибрано");
        return RedirectToPage(new { id });
    }

    /// <summary>
    /// Учасники, яких бачить і може оцінювати поточний користувач: адміністратор — усіх;
    /// викладач — лише тих, хто виступає за його чинним записом. Участь без запису викладачу недоступна.
    /// </summary>
    private IQueryable<EventParticipant> VisibleParticipants(int eventId)
    {
        var q = db.EventParticipants.Where(p => p.EventId == eventId);
        if (TeacherScope is int ts)
        {
            const string active = Domain.EnrollmentStatus.Active, paused = Domain.EnrollmentStatus.Paused;
            q = q.Where(p => p.EnrollmentId != null && p.Enrollment!.TeacherId == ts
                             && (p.Enrollment.Status == active || p.Enrollment.Status == paused));
        }
        return q;
    }

    private async Task<bool> LoadAsync(int id)
    {
        var ev = await db.Events.AsNoTracking().Include(e => e.Classroom).FirstOrDefaultAsync(e => e.Id == id);
        if (ev is null) return false;
        Event = ev;
        var admin = User.IsAdmin();
        TotalParticipants = await db.EventParticipants.CountAsync(p => p.EventId == id);
        var rows = await VisibleParticipants(id).AsNoTracking().OrderBy(p => p.Student!.FullName)
            .Select(p => new
            {
                p.Id, p.StudentId, Student = p.Student!.FullName, p.EnrollmentId,
                Course = p.Enrollment!.Course!.Name, Teacher = p.Enrollment.Teacher!.FullName, p.Piece, p.Grade
            })
            .ToListAsync();

        // Для звірки адміністратору потрібні програми учнів, у яких участь ще не прив'язана
        var unlinked = rows.Where(r => r.EnrollmentId is null).Select(r => r.StudentId).ToList();
        var options = admin && unlinked.Count > 0
            ? await db.Enrollments.AsNoTracking().Where(e => unlinked.Contains(e.StudentId))
                .Select(e => new { e.Id, e.StudentId, Text = e.Course!.Name + (e.Teacher != null ? " (" + e.Teacher.FullName + ")" : "") })
                .ToListAsync()
            : [];
        Participants = rows.Select(r => new ParticipantVm(r.Id, r.StudentId, r.Student, r.Course, r.Teacher, r.Piece, r.Grade,
                r.EnrollmentId is null,
                r.EnrollmentId is null && admin ? Options(options.Where(o => o.StudentId == r.StudentId), o => o.Id, o => o.Text) : null))
            .ToList();

        if (admin)
        {
            const string active = Domain.EnrollmentStatus.Active, paused = Domain.EnrollmentStatus.Paused;
            var taken = await db.EventParticipants.Where(p => p.EventId == id).Select(p => p.StudentId).ToListAsync();
            var list = await db.Enrollments.AsNoTracking()
                .Where(e => (e.Status == active || e.Status == paused) && !taken.Contains(e.StudentId))
                .OrderBy(e => e.Student!.FullName).ThenBy(e => e.Course!.Name)
                .Select(e => new { e.Id, Text = e.Student!.FullName + " — " + e.Course!.Name + (e.Teacher != null ? " (" + e.Teacher.FullName + ")" : "") })
                .ToListAsync();
            Candidates = Options(list, e => e.Id, e => e.Text);
        }
        return true;
    }
}

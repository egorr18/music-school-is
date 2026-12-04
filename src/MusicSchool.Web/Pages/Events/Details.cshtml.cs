using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Models;

namespace MusicSchool.Web.Pages.Events;

/// <summary>
/// Подія з учасниками. Адміністратор додає/прибирає учасників і виставляє оцінки всім;
/// викладач виставляє оцінки лише своїм учням (перевірка на сервері, не лише в інтерфейсі).
/// Бізнес-правило 7: оцінка 1–12 і лише для подій типу «іспит» або «конкурс».
/// </summary>
public class DetailsModel(AppDbContext db) : AppPageModel
{
    public record ParticipantVm(int Id, int StudentId, string Student, string? Piece, byte? Grade, bool CanGrade);
    public SchoolEvent Event { get; private set; } = null!;
    public bool Graded => Domain.EventType.Graded.Contains(Event.Type);
    public List<ParticipantVm> Participants { get; private set; } = [];
    public SelectList Candidates { get; private set; } = null!;
    [BindProperty] public int NewStudentId { get; set; }
    [BindProperty] public string? NewPiece { get; set; }
    [BindProperty] public Dictionary<int, byte?> Grades { get; set; } = [];

    public async Task<IActionResult> OnGetAsync(int id) => await LoadAsync(id) ? Page() : NotFound();

    public async Task<IActionResult> OnPostGradesAsync(int id)
    {
        var ev = await db.Events.FindAsync(id);
        if (ev is null) return NotFound();
        if (!Domain.EventType.Graded.Contains(ev.Type))
        {
            Toast("Концерт не оцінюється: оцінки виставляються лише за іспити й конкурси", "danger");
            return RedirectToPage(new { id });
        }
        var allowed = await AllowedParticipantIdsAsync(id);
        var participants = await db.EventParticipants.Where(p => p.EventId == id && allowed.Contains(p.Id)).ToListAsync();
        var bad = Grades.Values.Any(g => g is < 1 or > 12);
        if (bad)
        {
            Toast("Оцінка має бути від 1 до 12", "danger");
            return RedirectToPage(new { id });
        }
        var changed = 0;
        foreach (var p in participants)
            if (Grades.TryGetValue(p.Id, out var g) && p.Grade != g) { p.Grade = g; changed++; }
        var skipped = Grades.Keys.Except(participants.Select(p => p.Id)).Any();   // спроба оцінити чужого учня
        if (!await TrySaveAsync(db))
            Toast(ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage, "danger");
        else if (skipped)
            Toast($"Збережено оцінок: {changed}. Інші пропущено: ви можете оцінювати лише своїх учнів", "warning");
        else
            Toast(changed == 0 ? "Змін немає" : $"Збережено оцінок: {changed}");
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostAddAsync(int id)
    {
        if (!User.IsAdmin()) return Forbid();
        if (!await db.Events.AnyAsync(e => e.Id == id)) return NotFound();
        if (NewStudentId <= 0) { Toast("Оберіть учня", "danger"); return RedirectToPage(new { id }); }
        db.EventParticipants.Add(new EventParticipant { EventId = id, StudentId = NewStudentId, Piece = string.IsNullOrWhiteSpace(NewPiece) ? null : NewPiece.Trim()[..Math.Min(150, NewPiece.Trim().Length)] });
        Toast(await TrySaveAsync(db) ? "Учасника додано" : ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage,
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

    /// <summary>Учасники, яких поточний користувач має право оцінювати.</summary>
    private async Task<List<int>> AllowedParticipantIdsAsync(int eventId)
    {
        var scope = TeacherScope;
        return await db.EventParticipants.Where(p => p.EventId == eventId)
            .Where(p => scope == null || p.Student!.Enrollments.Any(e => e.TeacherId == scope))
            .Select(p => p.Id).ToListAsync();
    }

    private async Task<bool> LoadAsync(int id)
    {
        var ev = await db.Events.AsNoTracking().Include(e => e.Classroom).FirstOrDefaultAsync(e => e.Id == id);
        if (ev is null) return false;
        Event = ev;
        var allowed = await AllowedParticipantIdsAsync(id);
        Participants = (await db.EventParticipants.AsNoTracking().Where(p => p.EventId == id).OrderBy(p => p.Student!.FullName)
                .Select(p => new { p.Id, p.StudentId, p.Student!.FullName, p.Piece, p.Grade }).ToListAsync())
            .Select(p => new ParticipantVm(p.Id, p.StudentId, p.FullName, p.Piece, p.Grade, allowed.Contains(p.Id))).ToList();
        if (User.IsAdmin())
        {
            var taken = Participants.Select(p => p.StudentId).ToList();
            Candidates = Options(await db.Students.AsNoTracking().Where(s => !taken.Contains(s.Id)).OrderBy(s => s.FullName).ToListAsync(), s => s.Id, s => s.FullName);
        }
        return true;
    }
}

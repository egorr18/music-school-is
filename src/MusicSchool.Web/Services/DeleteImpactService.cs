using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;

namespace MusicSchool.Web.Services;

/// <summary>
/// Перед видаленням показує, що станеться з пов'язаними даними: що видалиться каскадно (ON DELETE CASCADE),
/// що залишиться без зв'язку (SET NULL), а що заблокує видалення (RESTRICT / NO ACTION: оплати й оцінки зберігаються).
/// </summary>
public class DeleteImpactService(AppDbContext db)
{
    public record Impact(string Title, List<string> Effects, string? Blocker);

    public async Task<Impact?> GetAsync(string entity, int id)
    {
        switch (entity)
        {
            case "student":
            {
                var s = await db.Students.Where(x => x.Id == id).Select(x => new
                {
                    x.FullName, E = x.Enrollments.Count, L = x.Enrollments.SelectMany(e => e.Lessons).Count(),
                    P = x.Enrollments.SelectMany(e => e.Payments).Count(), Ev = x.Participations.Count
                }).FirstOrDefaultAsync();
                if (s is null) return null;
                // Оплати й участь у подіях — історичні факти: FK з NO ACTION не дасть їх видалити
                var blocker = s.P > 0 || s.Ev > 0
                    ? $"Видалення неможливе: учень має історію ({s.P} оплат, {s.Ev} участей у подіях). Щоб прибрати його з активних, змініть статус записів на «завершив»."
                    : null;
                return new($"Учень «{s.FullName}»", blocker is null ? Effects(("записів на програми", s.E), ("занять у розкладі", s.L)) : [], blocker);
            }
            case "teacher":
            {
                var t = await db.Teachers.Where(x => x.Id == id).Select(x => new { x.FullName, E = x.Enrollments.Count }).FirstOrDefaultAsync();
                return t is null ? null : new($"Викладач «{t.FullName}»",
                    t.E > 0 ? [$"У {t.E} записах учнів не стане викладача (записи збережуться, викладача можна буде призначити знову)."] : [], null);
            }
            case "department":
            {
                var d = await db.Departments.Where(x => x.Id == id).Select(x => new { x.Name, T = x.Teachers.Count }).FirstOrDefaultAsync();
                return d is null ? null : new($"Відділ «{d.Name}»",
                    d.T > 0 ? [$"{d.T} викладачів залишаться без відділу."] : [], null);
            }
            case "instrument":
            {
                var i = await db.Instruments.Where(x => x.Id == id).Select(x => new { x.Name, C = x.Courses.Count }).FirstOrDefaultAsync();
                return i is null ? null : new($"Інструмент «{i.Name}»", [],
                    i.C > 0 ? $"Видалення неможливе: за інструментом є {i.C} навчальних програм. Спочатку видаліть або змініть їх." : null);
            }
            case "course":
            {
                var c = await db.Courses.Where(x => x.Id == id).Select(x => new { x.Name, E = x.Enrollments.Count }).FirstOrDefaultAsync();
                return c is null ? null : new($"Програма «{c.Name}»", [],
                    c.E > 0 ? $"Видалення неможливе: на програму записано {c.E} учнів." : null);
            }
            case "classroom":
            {
                var r = await db.Classrooms.Where(x => x.Id == id).Select(x => new { x.Number, L = x.Lessons.Count }).FirstOrDefaultAsync();
                return r is null ? null : new($"Аудиторія {r.Number}", [],
                    r.L > 0 ? $"Видалення неможливе: в аудиторії {r.L} занять за розкладом. Спочатку перенесіть їх." : null);
            }
            case "enrollment":
            {
                var e = await db.Enrollments.Where(x => x.Id == id).Select(x => new
                {
                    S = x.Student!.FullName, C = x.Course!.Name, L = x.Lessons.Count, P = x.Payments.Count, Ev = x.Participations.Count
                }).FirstOrDefaultAsync();
                if (e is null) return null;
                var blocker = e.P > 0 || e.Ev > 0
                    ? $"Видалення неможливе: за записом є {e.P} оплат і {e.Ev} участей у подіях. Змініть статус запису на «завершив»."
                    : null;
                return new($"Запис «{e.S} — {e.C}»", blocker is null ? Effects(("занять у розкладі", e.L)) : [], blocker);
            }
            case "lesson":
            {
                var l = await db.Lessons.Where(x => x.Id == id).Select(x => new { x.Day, x.StartTime, S = x.Enrollment!.Student!.FullName }).FirstOrDefaultAsync();
                return l is null ? null : new($"Заняття: {Models.Domain.DayNames[l.Day]}, {l.StartTime:HH\\:mm}, {l.S}", [], null);
            }
            case "payment":
            {
                var p = await db.Payments.Where(x => x.Id == id).Select(x => new { x.Amount, x.PeriodMonth, S = x.Enrollment!.Student!.FullName }).FirstOrDefaultAsync();
                return p is null ? null : new($"Оплата {p.Amount:N0} грн за {p.PeriodMonth:MM.yyyy} ({p.S})", [], null);
            }
            case "event":
            {
                var ev = await db.Events.Where(x => x.Id == id).Select(x => new { x.Title, P = x.Participants.Count }).FirstOrDefaultAsync();
                return ev is null ? null : new($"Подія «{ev.Title}»", Effects(("учасників з оцінками", ev.P)), null);
            }
            default:
                return null;
        }
    }

    private static List<string> Effects(params (string What, int Count)[] items) =>
        items.Where(i => i.Count > 0).Select(i => $"Буде також видалено {i.Count} {i.What}.").ToList();
}

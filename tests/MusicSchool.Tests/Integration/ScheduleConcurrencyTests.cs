using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Models;
using MusicSchool.Web.Services;

namespace MusicSchool.Tests.Integration;

/// <summary>
/// Розклад під одночасними змінами: два незалежні підключення до SQL Server (як два адміністратори)
/// намагаються зберегти заняття з перетином в одній аудиторії. Без спільного блокування обидва побачили б
/// вільну аудиторію (унікальний індекс ловить лише однаковий час початку, а тут 15:00 і 15:30).
/// </summary>
public class ScheduleConcurrencyTests(SqlServerFixture f) : IClassFixture<SqlServerFixture>
{
    [SqlFact]
    public async Task TwoAdmins_SavingOverlappingLessons_OnlyOneSucceeds()
    {
        // Середа, ауд. 102 (без фортепіано): скрипка Олени 15:00–15:45 і скрипка Петра 15:30–16:15
        var a = new Lesson { EnrollmentId = f.ViolinEnrollmentId, ClassroomId = f.PlainRoomId, Day = 3, StartTime = new(15, 0), DurationMin = 45 };
        var b = new Lesson { EnrollmentId = f.PetroViolinEnrollmentId, ClassroomId = f.PlainRoomId, Day = 3, StartTime = new(15, 30), DurationMin = 45 };
        // Богдан веде обидва записи — отже, конфлікт і за аудиторією, і за викладачем; головне, що не вдасться зберегти обидва

        var results = await Task.WhenAll(SaveAsync(a), SaveAsync(b));

        Assert.Single(results, saved => saved);
        await using var db = f.NewDb();
        Assert.Equal(1, await db.Lessons.CountAsync(l => l.ClassroomId == f.PlainRoomId && l.Day == 3));
    }

    /// <summary>Те саме, що робить форма заняття: перевірка, пауза (щоб гарантовано перетнутися в часі), запис.</summary>
    private async Task<bool> SaveAsync(Lesson lesson)
    {
        await using var db = f.NewDb();
        var schedule = new ScheduleService(db);
        var saved = false;
        var locked = await schedule.InScheduleLockAsync(async () =>
        {
            var problems = await schedule.CheckAsync(lesson);
            if (problems.Count > 0) return false;
            await Task.Delay(700);   // вікно гонки: інший запит тим часом теж перевіряє
            db.Lessons.Add(lesson);
            await db.SaveChangesAsync();
            saved = true;
            return true;
        });
        Assert.True(locked);
        return saved;
    }

    [SqlFact]
    public async Task ChangingEnrollmentTeacher_ChecksTheirScheduledLessons()
    {
        // Фортепіано Олени: пн 15:00 (ауд. 101). Богдан у пн 15:00 уже веде Петра (ауд. 102).
        await using var db = f.NewDb();
        var schedule = new ScheduleService(db);
        var e = await db.Enrollments.SingleAsync(x => x.Id == f.PianoEnrollmentId);
        e.TeacherId = f.BohdanId;

        var problems = await schedule.CheckEnrollmentChangeAsync(e);

        Assert.Contains(problems, p => p.Contains("Викладач") && p.Contains("Шевчук"));
    }

    [SqlFact]
    public async Task FinishingEnrollment_DoesNotRequireScheduleCheck()
    {
        await using var db = f.NewDb();
        var e = await db.Enrollments.SingleAsync(x => x.Id == f.PianoEnrollmentId);
        e.TeacherId = f.BohdanId;
        e.Status = Domain.EnrollmentStatus.Finished;
        Assert.Empty(await new ScheduleService(db).CheckEnrollmentChangeAsync(e));
    }
}

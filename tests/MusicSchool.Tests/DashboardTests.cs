using MusicSchool.Web.Models;
using MusicSchool.Web.Services;

namespace MusicSchool.Tests;

/// <summary>Головна: лічильник занять на сьогодні й найближче заняття викладача.</summary>
public class DashboardTests
{
    private static readonly DateTime Monday = new(2026, 12, 7);

    private static ReportService Reports(TestDb t) => new(t.Db, new PaymentService(t.Db));

    /// <summary>n занять у понеділок у викладача T1, щогодини з 09:00, по 45 хв.</summary>
    private static void AddMondayLessons(TestDb t, int n)
    {
        for (var i = 0; i < n; i++)
            t.Db.Lessons.Add(new Lesson { EnrollmentId = t.PianoE.Id, ClassroomId = t.PianoRoom.Id, Day = 1, StartTime = new(9 + i, 0), DurationMin = 45 });
        t.Db.SaveChanges();
    }

    [Fact]
    public async Task MoreThanShownLessons_CounterShowsAllRemaining()
    {
        using var t = new TestDb();
        AddMondayLessons(t, 9);

        var d = await Reports(t).DashboardAsync(t.T1.Id, Monday.AddHours(8));

        Assert.Equal(9, d.TodayLessonsLeft);
        Assert.Equal(ReportService.DashboardLessonsShown, d.TodayLessons.Count);
    }

    [Fact]
    public async Task FinishedLessons_AreNotCounted_LessonInProgressIs()
    {
        using var t = new TestDb();
        AddMondayLessons(t, 9);   // 09:00 … 17:00

        var d = await Reports(t).DashboardAsync(t.T1.Id, Monday.AddHours(12).AddMinutes(10));   // 12:00–12:45 іде

        Assert.Equal(6, d.TodayLessonsLeft);   // 12, 13, 14, 15, 16, 17
        Assert.Equal(new TimeOnly(12, 0), d.Next!.Start);
    }

    [Fact]
    public async Task NoLessonsLeftToday_TeacherSeesNextTeachingDay()
    {
        using var t = new TestDb();
        AddMondayLessons(t, 2);
        t.Db.Lessons.Add(new Lesson { EnrollmentId = t.OtherStudentSameTeacherE.Id, ClassroomId = t.PianoRoom.Id, Day = 3, StartTime = new(14, 0), DurationMin = 60 });
        t.Db.SaveChanges();

        var d = await Reports(t).DashboardAsync(t.T1.Id, Monday.AddHours(19));

        Assert.Equal(0, d.TodayLessonsLeft);
        Assert.Equal((byte)3, d.NextDay);   // вівторок порожній — наступний навчальний день середа
        Assert.Equal("Гончаренко Олег Петрович", d.Next!.Student);
        Assert.Equal(t.OtherStudentSameTeacherE.StudentId, d.Next.StudentId);
        Assert.Equal(3, d.WeekLessons);
    }

    [Fact]
    public async Task NextTeachingDay_WrapsToNextWeek()
    {
        using var t = new TestDb();
        AddMondayLessons(t, 1);

        var d = await Reports(t).DashboardAsync(t.T1.Id, Monday.AddDays(4).AddHours(10));   // п'ятниця

        Assert.Equal((byte)1, d.NextDay);
        Assert.Equal(new TimeOnly(9, 0), d.Next!.Start);
    }

    [Fact]
    public async Task OtherTeachersLessons_AreNotShown()
    {
        using var t = new TestDb();
        AddMondayLessons(t, 3);

        var d = await Reports(t).DashboardAsync(t.T2.Id, Monday.AddHours(8));

        Assert.Equal(0, d.TodayLessonsLeft);
        Assert.Null(d.Next);
        Assert.Empty(d.ByCategory);   // аналітика всієї школи — лише адміністратору
    }
}

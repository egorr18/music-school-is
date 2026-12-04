using MusicSchool.Web.Models;
using MusicSchool.Web.Services;

namespace MusicSchool.Tests;

/// <summary>Бізнес-правила 1–3: перетини в аудиторії, у викладача, фортепіано–аудиторія, межі навчального дня.</summary>
public class ScheduleRulesTests
{
    [Theory]
    [InlineData("15:00", 45, "15:30", 45, true)]   // часткове накладання
    [InlineData("15:00", 45, "15:45", 45, false)]  // впритул — дозволено
    [InlineData("15:00", 90, "15:15", 30, true)]   // вкладене заняття
    [InlineData("16:00", 30, "15:00", 60, false)]  // друге закінчується рівно на початку першого
    public void Overlaps_checks_time_intervals(string a, int aDur, string b, int bDur, bool expected) =>
        Assert.Equal(expected, ScheduleService.Overlaps(TimeOnly.Parse(a), aDur, TimeOnly.Parse(b), bDur));

    [Fact]
    public async Task Room_conflict_is_detected_for_overlapping_lesson()
    {
        using var t = new TestDb();
        t.AddExistingLesson();
        // Інший учень з іншим викладачем у тій самій аудиторії 101, понеділок 15:30 (перетин 15:30–15:45)
        t.OtherStudentSameTeacherE.TeacherId = t.T2.Id;
        await t.Db.SaveChangesAsync();
        var lesson = new Lesson { EnrollmentId = t.OtherStudentSameTeacherE.Id, ClassroomId = t.PianoRoom.Id, Day = 1, StartTime = new(15, 30), DurationMin = 45 };
        var problems = await new ScheduleService(t.Db).CheckAsync(lesson);
        Assert.Contains(problems, p => p.StartsWith("Аудиторія 101 зайнята 15:00–15:45"));
    }

    [Fact]
    public async Task Teacher_conflict_is_detected_in_another_room()
    {
        using var t = new TestDb();
        t.AddExistingLesson();
        // Той самий викладач T1 з іншим учнем, але в іншій аудиторії 103
        var room = new Classroom { Number = "103", Capacity = 2, HasPiano = true };
        t.Db.Classrooms.Add(room); await t.Db.SaveChangesAsync();
        var lesson = new Lesson { EnrollmentId = t.OtherStudentSameTeacherE.Id, ClassroomId = room.Id, Day = 1, StartTime = new(15, 15), DurationMin = 30 };
        var problems = await new ScheduleService(t.Db).CheckAsync(lesson);
        Assert.Contains(problems, p => p.StartsWith("Викладач Коваленко І. П."));
    }

    [Fact]
    public async Task Adjacent_lesson_has_no_conflicts()
    {
        using var t = new TestDb();
        t.AddExistingLesson();
        var lesson = new Lesson { EnrollmentId = t.OtherStudentSameTeacherE.Id, ClassroomId = t.PianoRoom.Id, Day = 1, StartTime = new(15, 45), DurationMin = 45 };
        Assert.Empty(await new ScheduleService(t.Db).CheckAsync(lesson));
    }

    [Fact]
    public async Task Piano_course_requires_room_with_piano()
    {
        using var t = new TestDb();
        var lesson = new Lesson { EnrollmentId = t.PianoE.Id, ClassroomId = t.PlainRoom.Id, Day = 2, StartTime = new(10, 0), DurationMin = 45 };
        var problems = await new ScheduleService(t.Db).CheckAsync(lesson);
        Assert.Contains(problems, p => p.Contains("потрібна аудиторія з фортепіано"));
    }

    [Fact]
    public async Task Lesson_must_end_before_20_00()
    {
        using var t = new TestDb();
        var lesson = new Lesson { EnrollmentId = t.GuitarE.Id, ClassroomId = t.PlainRoom.Id, Day = 3, StartTime = new(19, 45), DurationMin = 30 };
        var problems = await new ScheduleService(t.Db).CheckAsync(lesson);
        Assert.Contains(problems, p => p.Contains("20:00"));
    }
}

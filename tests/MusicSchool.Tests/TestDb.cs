using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Models;

namespace MusicSchool.Tests;

/// <summary>
/// Невелика база в пам'яті з мінімальним набором даних для перевірки бізнес-правил:
/// дві аудиторії (з фортепіано і без), два викладачі, фортепіано й гітара, три учні.
/// </summary>
public sealed class TestDb : IDisposable
{
    public AppDbContext Db { get; }
    public Classroom PianoRoom = null!, PlainRoom = null!;
    public Teacher T1 = null!, T2 = null!;
    public Enrollment PianoE = null!, GuitarE = null!, OtherStudentSameTeacherE = null!, FinishedE = null!;

    public TestDb()
    {
        Db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options) { AuditEnabled = false };
        Seed();
    }

    private void Seed()
    {
        var piano = new Instrument { Name = "Фортепіано", Category = "клавішні", RequiresPiano = true };
        var guitar = new Instrument { Name = "Гітара", Category = "струнні" };
        var cPiano = new Course { Name = "Фортепіано", Instrument = piano, DurationYears = 7, MonthlyFee = 1000 };
        var cGuitar = new Course { Name = "Гітара", Instrument = guitar, DurationYears = 5, MonthlyFee = 800 };
        PianoRoom = new Classroom { Number = "101", Capacity = 2, HasPiano = true };
        PlainRoom = new Classroom { Number = "102", Capacity = 2, HasPiano = false };
        T1 = new Teacher { FullName = "Коваленко Ірина Петрівна", Phone = "+380501111111", Salary = 15000, HireDate = new(2020, 9, 1) };
        T2 = new Teacher { FullName = "Мельник Сергій Олегович", Phone = "+380502222222", Salary = 14000, HireDate = new(2019, 9, 1) };
        var start = new DateOnly(2025, 9, 1);
        Student S(string name) => new() { FullName = name, BirthDate = new(2014, 3, 1), ParentPhone = "+380670000000", EnrollmentDate = start };
        var s1 = S("Бойко Тимофій Іванович"); var s2 = S("Гончаренко Олег Петрович"); var s3 = S("Рибак Ольга Сергіївна");
        PianoE = new Enrollment { Student = s1, Course = cPiano, Teacher = T1, StartDate = start, Status = Domain.EnrollmentStatus.Active };
        GuitarE = new Enrollment { Student = s1, Course = cGuitar, Teacher = T2, StartDate = start, Status = Domain.EnrollmentStatus.Active };
        OtherStudentSameTeacherE = new Enrollment { Student = s2, Course = cPiano, Teacher = T1, StartDate = start, Status = Domain.EnrollmentStatus.Active };
        FinishedE = new Enrollment { Student = s3, Course = cGuitar, Teacher = T2, StartDate = start, Status = Domain.EnrollmentStatus.Finished };
        Db.AddRange(PianoE, GuitarE, OtherStudentSameTeacherE, FinishedE, PlainRoom, PianoRoom);
        Db.SaveChanges();
    }

    /// <summary>Наявне заняття: учень s1, фортепіано, ауд. 101, понеділок 15:00–15:45.</summary>
    public Lesson AddExistingLesson()
    {
        var l = new Lesson { EnrollmentId = PianoE.Id, ClassroomId = PianoRoom.Id, Day = 1, StartTime = new(15, 0), DurationMin = 45 };
        Db.Lessons.Add(l);
        Db.SaveChanges();
        return l;
    }

    public void Dispose() => Db.Dispose();
}

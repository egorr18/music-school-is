using System.ComponentModel.DataAnnotations;
using MusicSchool.Web.Models;
using MusicSchool.Web.Services;

namespace MusicSchool.Tests;

/// <summary>Правила 5–9: оплати, вік учня, оцінки, боржники, навантаження викладачів.</summary>
public class OtherRulesTests
{
    private static List<ValidationResult> Validate(object o)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(o, new ValidationContext(o), results, validateAllProperties: true);
        return results;
    }

    [Theory]
    [InlineData(2021, false)]  // 4 роки на дату вступу — замало
    [InlineData(2016, true)]   // 9 років — норма
    [InlineData(2006, false)]  // 19 років — забагато
    public void Student_age_on_enrollment_must_be_5_to_18(int birthYear, bool valid)
    {
        var s = new Student { FullName = "Тестовий Учень Іванович", ParentPhone = "+380671234567",
            BirthDate = new(birthYear, 6, 1), EnrollmentDate = new(2025, 9, 1) };
        Assert.Equal(valid, Validate(s).Count == 0);
    }

    [Fact]
    public void Phone_must_match_ukrainian_format()
    {
        var s = new Student { FullName = "Тестовий Учень Іванович", ParentPhone = "0671234567",
            BirthDate = new(2015, 1, 1), EnrollmentDate = new(2025, 9, 1) };
        Assert.Contains(Validate(s), r => r.ErrorMessage == "Формат: +380XXXXXXXXX");
    }

    [Fact]
    public async Task Second_payment_for_same_month_is_rejected()
    {
        using var t = new TestDb();
        t.Db.Payments.Add(new Payment { EnrollmentId = t.PianoE.Id, Amount = 1000, PaymentDate = new(2025, 10, 3), PeriodMonth = new(2025, 10, 1), Method = "картка" });
        await t.Db.SaveChangesAsync();
        var duplicate = new Payment { EnrollmentId = t.PianoE.Id, Amount = 1000, PaymentDate = new(2025, 10, 20), PeriodMonth = new(2025, 10, 15), Method = "готівка" };
        var problems = await new PaymentService(t.Db).ValidateAsync(duplicate);
        Assert.Contains(problems, p => p.Contains("уже внесено"));
        Assert.Equal(new DateOnly(2025, 10, 1), duplicate.PeriodMonth);   // місяць нормалізується до 1-го числа
    }

    [Fact]
    public async Task Payment_for_finished_enrollment_is_rejected()
    {
        using var t = new TestDb();
        var p = new Payment { EnrollmentId = t.FinishedE.Id, Amount = 800, PaymentDate = new(2025, 10, 1), PeriodMonth = new(2025, 10, 1), Method = "готівка" };
        Assert.Contains(await new PaymentService(t.Db).ValidateAsync(p), x => x.Contains("завершив"));
    }

    [Theory]
    [InlineData("концерт", (byte)10, false)]
    [InlineData("іспит", (byte)10, true)]
    [InlineData("конкурс", (byte)12, true)]
    [InlineData("іспит", (byte)13, false)]
    public void Grade_only_for_exam_or_contest_and_1_to_12(string type, byte grade, bool ok) =>
        Assert.Equal(ok, EventRules.GradeProblem(type, grade) is null);

    [Fact]
    public void Debtors_are_active_enrollments_without_payment_for_month()
    {
        using var t = new TestDb();
        var month = new DateOnly(2025, 11, 1);
        t.Db.Payments.Add(new Payment { EnrollmentId = t.PianoE.Id, Amount = 1000, PaymentDate = new(2025, 11, 2), PeriodMonth = month, Method = "картка" });
        t.Db.SaveChanges();
        var unpaid = new PaymentService(t.Db).UnpaidEnrollments(month).Select(e => e.Id).ToList();
        Assert.DoesNotContain(t.PianoE.Id, unpaid);              // оплачено
        Assert.DoesNotContain(t.FinishedE.Id, unpaid);           // завершив — не боржник
        Assert.Contains(t.GuitarE.Id, unpaid);                   // активний, без оплати
        Assert.Contains(t.OtherStudentSameTeacherE.Id, unpaid);
    }

    [Fact]
    public async Task Teacher_load_sums_weekly_minutes_into_hours()
    {
        using var t = new TestDb();
        t.Db.Lessons.AddRange(
            new Lesson { EnrollmentId = t.PianoE.Id, ClassroomId = t.PianoRoom.Id, Day = 1, StartTime = new(15, 0), DurationMin = 45 },
            new Lesson { EnrollmentId = t.OtherStudentSameTeacherE.Id, ClassroomId = t.PianoRoom.Id, Day = 2, StartTime = new(15, 0), DurationMin = 45 },
            new Lesson { EnrollmentId = t.PianoE.Id, ClassroomId = t.PianoRoom.Id, Day = 4, StartTime = new(16, 0), DurationMin = 90 });
        await t.Db.SaveChangesAsync();
        var load = await new ReportService(t.Db, new PaymentService(t.Db)).TeacherLoadAsync(null);
        var k = load.Single(r => r.Teacher.StartsWith("Коваленко"));
        Assert.Equal(3, k.Lessons);
        Assert.Equal(3.0m, k.Hours);       // 45 + 45 + 90 = 180 хв
        Assert.Equal(2, k.Students);
    }
}

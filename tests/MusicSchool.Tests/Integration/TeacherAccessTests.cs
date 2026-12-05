using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Infrastructure;
using MusicSchool.Web.Services;
using static MusicSchool.Tests.Integration.SqlServerFixture;
using EventDetails = MusicSchool.Web.Pages.Events.DetailsModel;
using StudentDetails = MusicSchool.Web.Pages.Students.DetailsModel;
using StudentsIndex = MusicSchool.Web.Pages.Students.IndexModel;

namespace MusicSchool.Tests.Integration;

/// <summary>
/// Головний сценарій: Олена вчиться у Марії на фортепіано й у Богдана на скрипці (і колись — у Івана на гітарі,
/// запис завершено). Перевіряються чотири результати: що бачить кожен викладач у картці, що отримує в CSV,
/// яку оцінку може змінити і скільки разів оцінка потрапляє у звіт успішності.
/// </summary>
public class TeacherAccessTests(SqlServerFixture f) : IClassFixture<SqlServerFixture>
{
    // ---------- 1. Картка учня ----------

    [SqlFact]
    public async Task Card_Maria_SeesOnlyPiano_WithoutFinanceAndParentPhone()
    {
        await using var db = f.NewDb();
        var page = AsUser(new StudentDetails(db), Teacher(f.MariaId));
        Assert.IsType<PageResult>(await page.OnGetAsync(f.OlenaId));

        Assert.True(page.Restricted);
        Assert.Equal(["Фортепіано"], page.Enrollments.Select(e => e.Course));
        Assert.All(page.Enrollments, e => { Assert.Null(e.Fee); Assert.Null(e.PaidThisMonth); });
        Assert.Empty(page.Payments);
        Assert.Equal(["Фортепіано"], page.Lessons.Select(l => l.Course));
        Assert.Equal("", page.Student.ParentPhone);
        var ev = Assert.Single(page.Events);
        Assert.Equal("Фортепіано", ev.Course);
    }

    [SqlFact]
    public async Task Card_Bohdan_SeesOnlyViolin_AndNotThePianoExam()
    {
        await using var db = f.NewDb();
        var page = AsUser(new StudentDetails(db), Teacher(f.BohdanId));
        Assert.IsType<PageResult>(await page.OnGetAsync(f.OlenaId));

        Assert.Equal(["Скрипка"], page.Enrollments.Select(e => e.Course));
        Assert.Equal(["Скрипка"], page.Lessons.Select(l => l.Course));
        Assert.Empty(page.Payments);
        Assert.Empty(page.Events);   // Олена виступала за фортепіанною програмою — це не його оцінка
    }

    [SqlFact]
    public async Task Card_FinishedEnrollment_GivesNoAccess()
    {
        await using var db = f.NewDb();
        var page = AsUser(new StudentDetails(db), Teacher(f.IvanId));
        Assert.IsType<ForbidResult>(await page.OnGetAsync(f.OlenaId));
    }

    [SqlFact]
    public async Task Card_Admin_SeesEverything()
    {
        await using var db = f.NewDb();
        var page = AsUser(new StudentDetails(db), Admin());
        Assert.IsType<PageResult>(await page.OnGetAsync(f.OlenaId));
        Assert.False(page.Restricted);
        Assert.Equal(3, page.Enrollments.Count);
        Assert.Equal(2, page.Payments.Count);
        Assert.Equal(OlenaPhone, page.Student.ParentPhone);
    }

    // ---------- 2. Пошук і CSV ----------

    private async Task<string> CsvAsync(System.Security.Claims.ClaimsPrincipal user, string? q = null)
    {
        await using var db = f.NewDb();
        var page = AsUser(new StudentsIndex(db, new ReportService(db, new PaymentService(db)), new DeleteImpactService(db)), user);
        page.F.Q = q;
        var file = Assert.IsType<FileContentResult>(await page.OnGetCsvAsync());
        return Encoding.UTF8.GetString(file.FileContents);
    }

    [SqlFact]
    public async Task Csv_Teacher_HasOwnProgramsOnly_NoPhoneNoDebt()
    {
        var maria = await CsvAsync(Teacher(f.MariaId));
        var header = maria.Split('\n')[0];
        Assert.DoesNotContain("Телефон", header);
        Assert.DoesNotContain("Борг", header);
        Assert.DoesNotContain("+380", maria);
        var olena = maria.Split('\n').Single(l => l.Contains("Олена"));
        Assert.Contains("Фортепіано", olena);
        Assert.DoesNotContain("Скрипка", olena);
        Assert.DoesNotContain("Петро", maria);   // Петро вчиться лише у Богдана

        var bohdan = await CsvAsync(Teacher(f.BohdanId));
        var olenaB = bohdan.Split('\n').Single(l => l.Contains("Олена"));
        Assert.Contains("Скрипка", olenaB);
        Assert.DoesNotContain("Фортепіано", olenaB);

        Assert.DoesNotContain("Олена", await CsvAsync(Teacher(f.IvanId)));   // запис завершено
    }

    [SqlFact]
    public async Task Search_Teacher_CannotFindByParentPhone()
    {
        Assert.DoesNotContain("Олена", await CsvAsync(Teacher(f.MariaId), q: "1234567"));
        Assert.Contains("Олена", await CsvAsync(Admin(), q: "1234567"));
    }

    [SqlFact]
    public async Task Csv_Admin_HasPhoneAndDebt()
    {
        var csv = await CsvAsync(Admin());
        Assert.Contains("Телефон", csv.Split('\n')[0]);
        Assert.Contains(OlenaPhone, csv);
    }

    // ---------- 3. Хто може змінити оцінку ----------

    private async Task<byte?> GradeAsync()
    {
        await using var db = f.NewDb();
        return await db.EventParticipants.Where(p => p.Id == f.OlenaExamParticipantId).Select(p => p.Grade).SingleAsync();
    }

    private async Task PostGradeAsync(System.Security.Claims.ClaimsPrincipal user, byte grade)
    {
        await using var db = f.NewDb();
        var page = AsUser(new EventDetails(db), user);
        page.Grades = new() { [f.OlenaExamParticipantId] = grade };
        await page.OnPostGradesAsync(f.ExamId);
    }

    [SqlFact]
    public async Task Grade_OnlyTeacherOfThatEnrollment_CanChangeIt()
    {
        var before = await GradeAsync();

        await PostGradeAsync(Teacher(f.BohdanId), 3);   // Богдан теж учить Олену, але не за цією програмою
        Assert.Equal(before, await GradeAsync());

        await PostGradeAsync(Teacher(f.MariaId), 11);
        Assert.Equal((byte)11, await GradeAsync());

        await PostGradeAsync(Teacher(f.MariaId), 10);   // повертаємо, щоб не впливати на інші тести
        Assert.Equal((byte)10, await GradeAsync());
    }

    [SqlFact]
    public async Task EventPage_Teacher_SeesOnlyOwnParticipants()
    {
        await using var db = f.NewDb();
        var bohdan = AsUser(new EventDetails(db), Teacher(f.BohdanId));
        await bohdan.OnGetAsync(f.ExamId);
        Assert.Empty(bohdan.Participants);
        Assert.Equal(1, bohdan.TotalParticipants);

        var maria = AsUser(new EventDetails(db), Teacher(f.MariaId));
        await maria.OnGetAsync(f.ExamId);
        var p = Assert.Single(maria.Participants);
        Assert.Equal("Фортепіано", p.Course);
    }

    // ---------- 4. Скільки разів оцінка потрапляє у звіт ----------

    [SqlFact]
    public async Task PerformanceReport_CountsEachGradeOnce_ForItsProgram()
    {
        await using var db = f.NewDb();
        var reports = new ReportService(db, new PaymentService(db));
        var rows = await reports.PerformanceAsync(DateTime.Today.AddYears(-1), DateTime.Today.AddDays(1), 1, null);

        var row = Assert.Single(rows);   // не дві: оцінка не множиться на програми Олени
        Assert.Equal("Фортепіано", row.Course);
        Assert.Equal(1, row.Count);
        Assert.Empty(await reports.PerformanceAsync(DateTime.Today.AddYears(-1), DateTime.Today.AddDays(1), 1, f.BohdanId));
        Assert.Equal(0, await reports.UnlinkedGradesAsync(DateTime.Today.AddYears(-1), DateTime.Today.AddDays(1)));
    }

    [SqlFact]
    public async Task PerformanceSqlScript_CountsEachGradeOnce()
    {
        // Той самий запит 6 з db/queries.sql, виконаний на тестовій БД
        var script = await File.ReadAllTextAsync(Path.Combine(RepoRoot(), "db", "queries.sql"));
        var block = Regex.Match(script, @"-- 6\. Успішність.*?(?=^GO)", RegexOptions.Singleline | RegexOptions.Multiline).Value
            .Replace("@MinCount INT = 2", "@MinCount INT = 1");
        await using var con = new SqlConnection(f.ConnectionString);
        await con.OpenAsync();
        await using var cmd = new SqlCommand(block, con);
        await using var r = await cmd.ExecuteReaderAsync();
        var rows = new List<(string Course, int Grades)>();
        while (await r.ReadAsync()) rows.Add((r.GetString(1), r.GetInt32(2)));
        Assert.Equal([("Фортепіано", 1)], rows);
    }

    // ---------- Захист історії й журнал ----------

    [SqlFact]
    public async Task DeletingStudentWithPaymentsAndGrades_IsBlockedByDatabase()
    {
        await using var db = f.NewDb();
        db.Students.Remove(await db.Students.SingleAsync(s => s.Id == f.OlenaId));
        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.StartsWith("Неможливо видалити", DbErrorTranslator.Translate(ex));

        await using var check = f.NewDb();
        Assert.True(await check.Students.AnyAsync(s => s.Id == f.OlenaId));
        Assert.Equal(2, await check.Payments.CountAsync(p => p.Enrollment!.StudentId == f.OlenaId));
    }

    [SqlFact]
    public async Task Participation_CannotPointToAnotherStudentsEnrollment()
    {
        await using var db = f.NewDb();
        var p = await db.EventParticipants.SingleAsync(x => x.Id == f.OlenaExamParticipantId);
        p.EnrollmentId = f.PetroViolinEnrollmentId;   // запис Петра, а учасниця — Олена
        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Contains("FK_EventParticipants_Enrollments", ex.InnerException!.Message);
    }

    [SqlFact]
    public async Task Audit_IsWrittenWithChange_AndMasksParentPhone()
    {
        await using (var db = f.NewDb("admin@test"))
        {
            var s = await db.Students.SingleAsync(x => x.Id == f.PetroId);
            s.ParentPhone = "+380670000111";
            await db.SaveChangesAsync();
        }
        await using var check = f.NewDb();
        var log = await check.AuditLogs.Where(a => a.EntityName == "Student" && a.EntityId == f.PetroId.ToString())
            .OrderByDescending(a => a.Id).FirstAsync();
        Assert.Equal("admin@test", log.UserName);
        Assert.Contains("•••", log.ChangesJson);
        Assert.DoesNotContain("+380670000111", log.ChangesJson);
    }

    internal static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "MusicSchool.sln")) && !Directory.Exists(Path.Combine(dir.FullName, "db")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("Не знайдено корінь репозиторію");
    }
}

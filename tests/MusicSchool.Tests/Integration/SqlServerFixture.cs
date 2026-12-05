using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Data;
using MusicSchool.Web.Models;

namespace MusicSchool.Tests.Integration;

/// <summary>
/// Інтеграційні тести на справжньому SQL Server (не InMemory): міграції, FK/UNIQUE/CHECK, транзакції,
/// sp_getapplock і SQL, який генерує EF Core. Рядок підключення до сервера (без бази) береться
/// зі змінної середовища MUSICSCHOOL_TEST_SQL; без неї тести пропускаються.
/// Кожен клас тестів отримує окрему тимчасову БД, яку після завершення видаляє.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    public const string EnvVar = "MUSICSCHOOL_TEST_SQL";
    public static bool Enabled => !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(EnvVar));

    public string ConnectionString { get; private set; } = "";

    // Сценарій із рецензії: одна учениця, дві програми, два різні викладачі (+ завершений запис у третього)
    public int MariaId, BohdanId, IvanId, OlenaId, PetroId;
    public int PianoEnrollmentId, ViolinEnrollmentId, GuitarFinishedEnrollmentId, PetroViolinEnrollmentId;
    public int PianoRoomId, PlainRoomId, ExamId, OlenaExamParticipantId;
    public const string OlenaPhone = "+380671234567";

    public async Task InitializeAsync()
    {
        if (!Enabled) return;
        var b = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable(EnvVar))
        {
            InitialCatalog = "MusicSchoolTest_" + Guid.NewGuid().ToString("N")[..12]
        };
        ConnectionString = b.ConnectionString;
        await using var db = NewDb();
        await db.Database.MigrateAsync();
        await SeedAsync(db);
    }

    public async Task DisposeAsync()
    {
        if (!Enabled) return;
        await using var db = NewDb();
        await db.Database.EnsureDeletedAsync();
    }

    /// <summary>Новий контекст — як окремий HTTP-запит (окреме підключення, своя стратегія повторів).</summary>
    public AppDbContext NewDb(string user = "test") =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(ConnectionString, sql => sql.EnableRetryOnFailure(3)).Options, new TestUser(user));

    private async Task SeedAsync(AppDbContext db)
    {
        db.AuditEnabled = false;
        var start = new DateOnly(2025, 9, 1);
        var piano = new Instrument { Name = "Фортепіано", Category = "клавішні", RequiresPiano = true };
        var violin = new Instrument { Name = "Скрипка", Category = "струнні" };
        var guitar = new Instrument { Name = "Гітара", Category = "струнні" };
        var cPiano = new Course { Name = "Фортепіано", Instrument = piano, DurationYears = 7, MonthlyFee = 1000 };
        var cViolin = new Course { Name = "Скрипка", Instrument = violin, DurationYears = 7, MonthlyFee = 900 };
        var cGuitar = new Course { Name = "Гітара", Instrument = guitar, DurationYears = 5, MonthlyFee = 800 };
        var maria = new Teacher { FullName = "Ковальчук Марія Іванівна", Phone = "+380501110001", Salary = 15000, HireDate = new(2018, 9, 1) };
        var bohdan = new Teacher { FullName = "Шевчук Богдан Петрович", Phone = "+380501110002", Salary = 14000, HireDate = new(2019, 9, 1) };
        var ivan = new Teacher { FullName = "Мороз Іван Олегович", Phone = "+380501110003", Salary = 13000, HireDate = new(2020, 9, 1) };
        var olena = new Student { FullName = "Бондар Олена Сергіївна", BirthDate = new(2014, 5, 10), ParentPhone = OlenaPhone, EnrollmentDate = start };
        var petro = new Student { FullName = "Ткач Петро Андрійович", BirthDate = new(2013, 2, 3), ParentPhone = "+380679876543", EnrollmentDate = start };
        var pianoRoom = new Classroom { Number = "101", Capacity = 2, HasPiano = true };
        var plainRoom = new Classroom { Number = "102", Capacity = 2, HasPiano = false };

        var pianoE = new Enrollment { Student = olena, Course = cPiano, Teacher = maria, StartDate = start, Status = Domain.EnrollmentStatus.Active };
        var violinE = new Enrollment { Student = olena, Course = cViolin, Teacher = bohdan, StartDate = start, Status = Domain.EnrollmentStatus.Active };
        var guitarE = new Enrollment { Student = olena, Course = cGuitar, Teacher = ivan, StartDate = start, Status = Domain.EnrollmentStatus.Finished };
        var petroE = new Enrollment { Student = petro, Course = cViolin, Teacher = bohdan, StartDate = start, Status = Domain.EnrollmentStatus.Active };
        db.AddRange(pianoE, violinE, guitarE, petroE, pianoRoom, plainRoom);

        db.Lessons.AddRange(
            new Lesson { Enrollment = pianoE, Classroom = pianoRoom, Day = 1, StartTime = new(15, 0), DurationMin = 45 },
            new Lesson { Enrollment = violinE, Classroom = plainRoom, Day = 2, StartTime = new(16, 0), DurationMin = 45 },
            new Lesson { Enrollment = petroE, Classroom = plainRoom, Day = 1, StartTime = new(15, 0), DurationMin = 45 });

        var month = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);
        db.Payments.AddRange(
            new Payment { Enrollment = pianoE, Amount = 1000, PeriodMonth = month, PaymentDate = DateOnly.FromDateTime(DateTime.Today), Method = "картка" },
            new Payment { Enrollment = violinE, Amount = 900, PeriodMonth = month, PaymentDate = DateOnly.FromDateTime(DateTime.Today), Method = "готівка" });

        // Олена виступає на іспиті за фортепіанною програмою (запис до Марії) і отримує 10
        var exam = new SchoolEvent { Title = "Іспит з фаху", Type = Domain.EventType.Exam, EventDate = DateTime.Today.AddDays(-3).AddHours(14), Classroom = pianoRoom };
        var part = new EventParticipant { Event = exam, Student = olena, Enrollment = pianoE, Piece = "Етюд", Grade = 10 };
        db.Add(part);
        await db.SaveChangesAsync();

        (MariaId, BohdanId, IvanId, OlenaId, PetroId) = (maria.Id, bohdan.Id, ivan.Id, olena.Id, petro.Id);
        (PianoEnrollmentId, ViolinEnrollmentId, GuitarFinishedEnrollmentId, PetroViolinEnrollmentId) = (pianoE.Id, violinE.Id, guitarE.Id, petroE.Id);
        (PianoRoomId, PlainRoomId, ExamId, OlenaExamParticipantId) = (pianoRoom.Id, plainRoom.Id, exam.Id, part.Id);
    }

    // ---------- Користувачі й контекст сторінки ----------

    public static ClaimsPrincipal Admin() =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.Name, "admin"), new Claim(ClaimTypes.Role, Domain.Roles.Admin)], "test"));

    public static ClaimsPrincipal Teacher(int teacherId) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.Name, "teacher" + teacherId), new Claim(ClaimTypes.Role, Domain.Roles.Teacher),
            new Claim("teacher_id", teacherId.ToString())], "test"));

    /// <summary>Готує Razor Page для виклику обробника напряму: користувач, TempData.</summary>
    public static T AsUser<T>(T page, ClaimsPrincipal user) where T : PageModel
    {
        var http = new DefaultHttpContext { User = user };
        page.PageContext = new PageContext(new ActionContext(http, new RouteData(), new Microsoft.AspNetCore.Mvc.RazorPages.CompiledPageActionDescriptor()));
        page.TempData = new TempDataDictionary(http, new MemoryTempData());
        return page;
    }

    private sealed class MemoryTempData : ITempDataProvider
    {
        private IDictionary<string, object> _data = new Dictionary<string, object>();
        public IDictionary<string, object> LoadTempData(HttpContext context) => _data;
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) => _data = values;
    }

    private sealed class TestUser(string name) : ICurrentUser
    {
        public string? UserName => name;
    }
}

/// <summary>Тест, що потребує SQL Server: пропускається, якщо MUSICSCHOOL_TEST_SQL не задано.</summary>
public sealed class SqlFactAttribute : FactAttribute
{
    public SqlFactAttribute()
    {
        if (!SqlServerFixture.Enabled) Skip = $"Потрібен SQL Server: задайте змінну {SqlServerFixture.EnvVar}";
    }
}

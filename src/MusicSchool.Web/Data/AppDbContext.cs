using System.Text.Json;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using MusicSchool.Web.Models;

namespace MusicSchool.Web.Data;

/// <summary>
/// Контекст БД (EF Core). Містить таблиці предметної області й таблиці ASP.NET Identity.
/// Структура таблиць, ключі й обмеження описані у класах Data/Configurations (Fluent API).
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUser? currentUser = null)
    : IdentityDbContext<AppUser>(options)
{
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<Instrument> Instruments => Set<Instrument>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Classroom> Classrooms => Set<Classroom>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<SchoolEvent> Events => Set<SchoolEvent>();
    public DbSet<EventParticipant> EventParticipants => Set<EventParticipant>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        // Підхоплює всі класи IEntityTypeConfiguration<> з цієї збірки (папка Data/Configurations)
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    // ---------------- Журнал змін ----------------
    // Перед збереженням фіксуємо, що саме змінюється; після збереження (коли відомі нові Id)
    // записуємо рядки в таблицю AuditLog. Зміна даних і запис журналу виконуються в ОДНІЙ транзакції:
    // якщо запис журналу не вдасться, відкотиться й сама зміна (оплата, оцінка тощо).

    /// <summary>Вимикається лише під час початкового наповнення тестовими даними.</summary>
    public bool AuditEnabled { get; set; } = true;

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken ct = default)
    {
        if (!AuditEnabled) return await base.SaveChangesAsync(acceptAllChangesOnSuccess, ct);
        var pending = CollectAudit();
        if (pending.Count == 0) return await base.SaveChangesAsync(acceptAllChangesOnSuccess, ct);

        // Транзакцію вже відкрито зовні (наприклад, блокування розкладу) — журнал потрапляє в неї ж
        if (Database.CurrentTransaction is not null || !Database.IsRelational())
            return await SaveWithAuditAsync(pending, ct);

        // Власна транзакція через стратегію повторів (EnableRetryOnFailure вимагає саме так).
        // Після першого кроку зміни вже прийняті трекером, тож автоматичний повтор міг би записати журнал
        // без самих даних. Тому повтор не виконуємо: транзакцію відкочено, користувач отримує помилку.
        var attempt = 0;
        var strategy = Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            if (++attempt > 1)
                throw new DbUpdateException("Збереження перервано через тимчасову помилку БД; зміни відкочено. Повторіть дію.");
            await using var tx = await Database.BeginTransactionAsync(ct);
            var n = await SaveWithAuditAsync(pending, ct);
            await tx.CommitAsync(ct);
            return n;
        });
    }

    /// <summary>Зберігає зміни (стають відомі нові Id), потім рядки журналу. Викликається всередині транзакції.</summary>
    private async Task<int> SaveWithAuditAsync(List<PendingAudit> pending, CancellationToken ct)
    {
        var result = await base.SaveChangesAsync(acceptAllChangesOnSuccess: true, ct);
        foreach (var p in pending)
            AuditLogs.Add(p.ToLog());
        await base.SaveChangesAsync(acceptAllChangesOnSuccess: true, ct);
        return result;
    }

    private static readonly HashSet<Type> AuditedTypes =
    [
        typeof(Department), typeof(Teacher), typeof(Instrument), typeof(Course), typeof(Student),
        typeof(Classroom), typeof(Enrollment), typeof(Lesson), typeof(Payment), typeof(SchoolEvent),
        typeof(EventParticipant)
    ];

    /// <summary>
    /// Явний перелік полів, значення яких дозволено зберігати в журналі. Решта полів (телефони, e-mail,
    /// дата народження, ставка, а також будь-які нові поля, доки їх сюди не внесли) записуються
    /// лише як факт зміни зі значенням «•••», без персональних даних.
    /// </summary>
    private static readonly Dictionary<Type, HashSet<string>> AuditValueFields = new()
    {
        [typeof(Department)] = [nameof(Department.Name)],
        [typeof(Teacher)] = [nameof(Teacher.FullName), nameof(Teacher.HireDate), nameof(Teacher.DepartmentId)],
        [typeof(Instrument)] = [nameof(Instrument.Name), nameof(Instrument.Category), nameof(Instrument.RequiresPiano)],
        [typeof(Course)] = [nameof(Course.Name), nameof(Course.InstrumentId), nameof(Course.DurationYears), nameof(Course.MonthlyFee)],
        [typeof(Student)] = [nameof(Student.FullName), nameof(Student.EnrollmentDate)],
        [typeof(Classroom)] = [nameof(Classroom.Number), nameof(Classroom.Capacity), nameof(Classroom.HasPiano)],
        [typeof(Enrollment)] = [nameof(Enrollment.StudentId), nameof(Enrollment.CourseId), nameof(Enrollment.TeacherId), nameof(Enrollment.StartDate), nameof(Enrollment.Status)],
        [typeof(Lesson)] = [nameof(Lesson.EnrollmentId), nameof(Lesson.ClassroomId), nameof(Lesson.Day), nameof(Lesson.StartTime), nameof(Lesson.DurationMin)],
        [typeof(Payment)] = [nameof(Payment.EnrollmentId), nameof(Payment.Amount), nameof(Payment.PaymentDate), nameof(Payment.PeriodMonth), nameof(Payment.Method)],
        [typeof(SchoolEvent)] = [nameof(SchoolEvent.Title), nameof(SchoolEvent.Type), nameof(SchoolEvent.EventDate), nameof(SchoolEvent.ClassroomId)],
        [typeof(EventParticipant)] = [nameof(EventParticipant.EventId), nameof(EventParticipant.StudentId), nameof(EventParticipant.EnrollmentId), nameof(EventParticipant.Piece), nameof(EventParticipant.Grade)],
    };
    private const string Masked = "•••";

    private List<PendingAudit> CollectAudit()
    {
        ChangeTracker.DetectChanges();
        var user = currentUser?.UserName ?? "system";
        var list = new List<PendingAudit>();
        foreach (var e in ChangeTracker.Entries())
        {
            var type = e.Entity.GetType();
            if (!AuditedTypes.Contains(type)) continue;
            if (e.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted)) continue;
            var allowed = AuditValueFields.GetValueOrDefault(type) ?? [];

            var changes = new Dictionary<string, object?>();
            foreach (var p in e.Properties)
            {
                if (p.Metadata.IsConcurrencyToken || p.Metadata.IsPrimaryKey()) continue;
                var show = allowed.Contains(p.Metadata.Name);
                object? V(object? v) => show || v is null ? v : Masked;
                switch (e.State)
                {
                    case EntityState.Added:
                        changes[p.Metadata.Name] = new { after = V(p.CurrentValue) };
                        break;
                    case EntityState.Deleted:
                        changes[p.Metadata.Name] = new { before = V(p.OriginalValue) };
                        break;
                    case EntityState.Modified when p.IsModified && !Equals(p.OriginalValue, p.CurrentValue):
                        changes[p.Metadata.Name] = new { before = V(p.OriginalValue), after = V(p.CurrentValue) };
                        break;
                }
            }
            if (e.State == EntityState.Modified && changes.Count == 0) continue;
            list.Add(new PendingAudit(e, e.State, user, changes));
        }
        return list;
    }

    private sealed record PendingAudit(EntityEntry Entry, EntityState State, string User, Dictionary<string, object?> Changes)
    {
        public AuditLog ToLog() => new()
        {
            UserName = User,
            Action = State switch { EntityState.Added => "Create", EntityState.Deleted => "Delete", _ => "Update" },
            EntityName = Entry.Metadata.ClrType.Name,
            EntityId = Entry.Properties.First(p => p.Metadata.IsPrimaryKey()).CurrentValue?.ToString() ?? "",
            ChangesJson = JsonSerializer.Serialize(Changes, JsonOpts),
            CreatedAt = DateTime.UtcNow
        };
    }

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };
}

/// <summary>Хто зараз працює із системою (для журналу змін).</summary>
public interface ICurrentUser
{
    string? UserName { get; }
}

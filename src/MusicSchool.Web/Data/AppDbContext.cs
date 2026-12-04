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
    // записуємо рядки в таблицю AuditLog. Так кожна зміна через застосунок потрапляє в журнал.

    /// <summary>Вимикається лише під час початкового наповнення тестовими даними.</summary>
    public bool AuditEnabled { get; set; } = true;

    public override async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        if (!AuditEnabled) return await base.SaveChangesAsync(ct);
        var pending = CollectAudit();
        var result = await base.SaveChangesAsync(ct);
        if (pending.Count > 0)
        {
            foreach (var p in pending)
                AuditLogs.Add(p.ToLog());
            await base.SaveChangesAsync(ct);
        }
        return result;
    }

    private static readonly HashSet<Type> AuditedTypes =
    [
        typeof(Department), typeof(Teacher), typeof(Instrument), typeof(Course), typeof(Student),
        typeof(Classroom), typeof(Enrollment), typeof(Lesson), typeof(Payment), typeof(SchoolEvent),
        typeof(EventParticipant)
    ];

    private List<PendingAudit> CollectAudit()
    {
        ChangeTracker.DetectChanges();
        var user = currentUser?.UserName ?? "system";
        var list = new List<PendingAudit>();
        foreach (var e in ChangeTracker.Entries())
        {
            if (!AuditedTypes.Contains(e.Entity.GetType())) continue;
            if (e.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted)) continue;

            var changes = new Dictionary<string, object?>();
            foreach (var p in e.Properties)
            {
                if (p.Metadata.IsConcurrencyToken || p.Metadata.IsPrimaryKey()) continue;
                switch (e.State)
                {
                    case EntityState.Added:
                        changes[p.Metadata.Name] = new { after = p.CurrentValue };
                        break;
                    case EntityState.Deleted:
                        changes[p.Metadata.Name] = new { before = p.OriginalValue };
                        break;
                    case EntityState.Modified when p.IsModified && !Equals(p.OriginalValue, p.CurrentValue):
                        changes[p.Metadata.Name] = new { before = p.OriginalValue, after = p.CurrentValue };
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

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MusicSchool.Web.Models;

namespace MusicSchool.Web.Data.Configurations;

// Fluent API: фізична структура таблиць. Тут задаються типи стовпців, первинні й зовнішні ключі,
// поведінка при видаленні (ON DELETE), унікальність і CHECK-обмеження.
// Усі обмеження мають власні імена (PK_, FK_, UQ_, CK_), щоб їх було легко знайти в БД
// і перекласти помилку СУБД у зрозуміле повідомлення (Infrastructure/DbErrorTranslator).

internal static class Sql
{
    /// <summary>Формує список для IN (...) з юнікод-рядків: N'a', N'b'.</summary>
    public static string InList(IEnumerable<string> values) =>
        string.Join(", ", values.Select(v => $"N'{v.Replace("'", "''")}'"));
}

public class DepartmentConfig : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> b)
    {
        b.ToTable("Departments");
        b.Property(x => x.Name).HasMaxLength(50).IsRequired();
        b.HasIndex(x => x.Name).IsUnique().HasDatabaseName("UQ_Departments_Name");
    }
}

public class TeacherConfig : IEntityTypeConfiguration<Teacher>
{
    public void Configure(EntityTypeBuilder<Teacher> b)
    {
        b.ToTable("Teachers", t =>
        {
            t.HasCheckConstraint("CK_Teachers_Phone", "[Phone] LIKE '+380[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]'");
            t.HasCheckConstraint("CK_Teachers_Email", "[Email] IS NULL OR [Email] LIKE '%_@_%._%'");
            t.HasCheckConstraint("CK_Teachers_Salary", "[Salary] > 0");
        });
        b.Property(x => x.FullName).HasMaxLength(100).IsRequired();
        b.Property(x => x.Phone).HasMaxLength(13).IsUnicode(false).IsRequired();
        b.Property(x => x.Email).HasMaxLength(100).IsUnicode(false);
        b.Property(x => x.HireDate).HasColumnType("date");
        b.Property(x => x.Salary).HasColumnType("decimal(8,2)");
        b.Property(x => x.RowVersion).IsRowVersion();

        b.HasIndex(x => x.Phone).IsUnique().HasDatabaseName("UQ_Teachers_Phone");
        b.HasIndex(x => x.Email).IsUnique().HasDatabaseName("UQ_Teachers_Email").HasFilter("[Email] IS NOT NULL");
        b.HasIndex(x => x.FullName).HasDatabaseName("IX_Teachers_FullName");

        // Видалення відділу не видаляє викладачів: у них DepartmentId стає NULL
        b.HasOne(x => x.Department).WithMany(d => d.Teachers).HasForeignKey(x => x.DepartmentId)
            .OnDelete(DeleteBehavior.SetNull).HasConstraintName("FK_Teachers_Departments");
    }
}

public class InstrumentConfig : IEntityTypeConfiguration<Instrument>
{
    public void Configure(EntityTypeBuilder<Instrument> b)
    {
        b.ToTable("Instruments", t =>
            t.HasCheckConstraint("CK_Instruments_Category", $"[Category] IN ({Sql.InList(Domain.InstrumentCategories)})"));
        b.Property(x => x.Name).HasMaxLength(50).IsRequired();
        b.Property(x => x.Category).HasMaxLength(20).IsRequired();
        b.Property(x => x.RequiresPiano).HasDefaultValue(false);
        b.HasIndex(x => x.Name).IsUnique().HasDatabaseName("UQ_Instruments_Name");
    }
}

public class CourseConfig : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> b)
    {
        b.ToTable("Courses", t =>
        {
            t.HasCheckConstraint("CK_Courses_Duration", "[DurationYears] BETWEEN 1 AND 8");
            t.HasCheckConstraint("CK_Courses_Fee", "[MonthlyFee] >= 0");
        });
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.MonthlyFee).HasColumnType("decimal(8,2)");
        b.HasIndex(x => new { x.Name, x.InstrumentId }).IsUnique().HasDatabaseName("UQ_Courses_Name_Instrument");
        // Інструмент не можна видалити, поки за ним є програми
        b.HasOne(x => x.Instrument).WithMany(i => i.Courses).HasForeignKey(x => x.InstrumentId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_Courses_Instruments");
    }
}

public class StudentConfig : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> b)
    {
        b.ToTable("Students", t =>
        {
            t.HasCheckConstraint("CK_Students_Phone", "[ParentPhone] LIKE '+380[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]'");
            // Бізнес-правило 6: вік на дату вступу від 5 до 18 років
            t.HasCheckConstraint("CK_Students_Age",
                "[BirthDate] <= DATEADD(YEAR, -5, [EnrollmentDate]) AND [BirthDate] > DATEADD(YEAR, -19, [EnrollmentDate])");
        });
        b.Property(x => x.FullName).HasMaxLength(100).IsRequired();
        b.Property(x => x.ParentPhone).HasMaxLength(13).IsUnicode(false).IsRequired();
        b.Property(x => x.BirthDate).HasColumnType("date");
        b.Property(x => x.EnrollmentDate).HasColumnType("date").HasDefaultValueSql("CAST(GETDATE() AS date)");
        b.Property(x => x.RowVersion).IsRowVersion();
        b.HasIndex(x => x.FullName).HasDatabaseName("IX_Students_FullName");
    }
}

public class ClassroomConfig : IEntityTypeConfiguration<Classroom>
{
    public void Configure(EntityTypeBuilder<Classroom> b)
    {
        b.ToTable("Classrooms", t => t.HasCheckConstraint("CK_Classrooms_Capacity", "[Capacity] BETWEEN 1 AND 100"));
        b.Property(x => x.Number).HasMaxLength(10).IsRequired();
        b.Property(x => x.HasPiano).HasDefaultValue(false);
        b.HasIndex(x => x.Number).IsUnique().HasDatabaseName("UQ_Classrooms_Number");
    }
}

public class EnrollmentConfig : IEntityTypeConfiguration<Enrollment>
{
    public void Configure(EntityTypeBuilder<Enrollment> b)
    {
        b.ToTable("Enrollments", t =>
            t.HasCheckConstraint("CK_Enrollments_Status", $"[Status] IN ({Sql.InList(Domain.EnrollmentStatus.All)})"));
        b.Property(x => x.StartDate).HasColumnType("date");
        b.Property(x => x.Status).HasMaxLength(15).IsRequired().HasDefaultValue(Domain.EnrollmentStatus.Active);
        // Бізнес-правило 4: учень не може бути записаний на одну програму двічі
        b.HasIndex(x => new { x.StudentId, x.CourseId }).IsUnique().HasDatabaseName("UQ_Enrollments_Student_Course");
        // Альтернативний ключ (Id, StudentId): на нього посилається складений FK з EventParticipants,
        // щоб участь у події можна було прив'язати лише до запису того самого учня
        b.HasAlternateKey(x => new { x.Id, x.StudentId }).HasName("UQ_Enrollments_Id_Student");

        b.HasOne(x => x.Student).WithMany(s => s.Enrollments).HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Cascade).HasConstraintName("FK_Enrollments_Students");
        b.HasOne(x => x.Course).WithMany(c => c.Enrollments).HasForeignKey(x => x.CourseId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_Enrollments_Courses");
        // Бізнес-правило 8: видалення викладача не видаляє записи учнів
        b.HasOne(x => x.Teacher).WithMany(t => t.Enrollments).HasForeignKey(x => x.TeacherId)
            .OnDelete(DeleteBehavior.SetNull).HasConstraintName("FK_Enrollments_Teachers");
    }
}

public class LessonConfig : IEntityTypeConfiguration<Lesson>
{
    public void Configure(EntityTypeBuilder<Lesson> b)
    {
        b.ToTable("Lessons", t =>
        {
            t.HasCheckConstraint("CK_Lessons_Day", "[DayOfWeek] BETWEEN 1 AND 7");
            t.HasCheckConstraint("CK_Lessons_Duration", "[DurationMin] IN (30, 45, 60, 90)");
            t.HasCheckConstraint("CK_Lessons_Time",
                "[StartTime] >= '08:00' AND [StartTime] < '20:00' AND DATEADD(MINUTE, [DurationMin], [StartTime]) <= '20:00'");
        });
        b.Property(x => x.Day).HasColumnName("DayOfWeek").HasColumnType("tinyint");
        b.Property(x => x.StartTime).HasColumnType("time(0)");
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Ignore(x => x.EndTime);
        // Захист від точного збігу на рівні БД; перетини інтервалів перевіряє ScheduleService
        b.HasIndex(x => new { x.ClassroomId, x.Day, x.StartTime }).IsUnique().HasDatabaseName("UQ_Lessons_Room_Day_Time");
        b.HasIndex(x => new { x.Day, x.StartTime }).HasDatabaseName("IX_Lessons_Day_Time");

        b.HasOne(x => x.Enrollment).WithMany(e => e.Lessons).HasForeignKey(x => x.EnrollmentId)
            .OnDelete(DeleteBehavior.Cascade).HasConstraintName("FK_Lessons_Enrollments");
        b.HasOne(x => x.Classroom).WithMany(c => c.Lessons).HasForeignKey(x => x.ClassroomId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_Lessons_Classrooms");
    }
}

public class PaymentConfig : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> b)
    {
        b.ToTable("Payments", t =>
        {
            t.HasCheckConstraint("CK_Payments_Amount", "[Amount] > 0");
            t.HasCheckConstraint("CK_Payments_Method", $"[Method] IN ({Sql.InList(Domain.PaymentMethods)})");
            t.HasCheckConstraint("CK_Payments_PeriodMonth", "DAY([PeriodMonth]) = 1");
        });
        b.Property(x => x.Amount).HasColumnType("decimal(8,2)");
        b.Property(x => x.PaymentDate).HasColumnType("date");
        b.Property(x => x.PeriodMonth).HasColumnType("date");
        b.Property(x => x.Method).HasMaxLength(10).IsRequired();
        // Бізнес-правило 5: не більше однієї оплати за місяць для одного запису
        b.HasIndex(x => new { x.EnrollmentId, x.PeriodMonth }).IsUnique().HasDatabaseName("UQ_Payments_Enrollment_Month");
        b.HasIndex(x => x.PeriodMonth).HasDatabaseName("IX_Payments_PeriodMonth");

        // Оплата — фінансовий факт: запис (а отже й учня) з оплатами видалити не можна (NO ACTION)
        b.HasOne(x => x.Enrollment).WithMany(e => e.Payments).HasForeignKey(x => x.EnrollmentId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_Payments_Enrollments");
    }
}

public class EventConfig : IEntityTypeConfiguration<SchoolEvent>
{
    public void Configure(EntityTypeBuilder<SchoolEvent> b)
    {
        b.ToTable("Events", t =>
            t.HasCheckConstraint("CK_Events_Type", $"[Type] IN ({Sql.InList(Domain.EventType.All)})"));
        b.Property(x => x.Title).HasMaxLength(150).IsRequired();
        b.Property(x => x.Type).HasMaxLength(10).IsRequired();
        b.Property(x => x.EventDate).HasColumnType("datetime2(0)");
        b.HasIndex(x => x.EventDate).HasDatabaseName("IX_Events_EventDate");
        b.HasOne(x => x.Classroom).WithMany().HasForeignKey(x => x.ClassroomId)
            .OnDelete(DeleteBehavior.SetNull).HasConstraintName("FK_Events_Classrooms");
    }
}

public class EventParticipantConfig : IEntityTypeConfiguration<EventParticipant>
{
    public void Configure(EntityTypeBuilder<EventParticipant> b)
    {
        b.ToTable("EventParticipants", t => t.HasCheckConstraint("CK_EventParticipants_Grade", "[Grade] IS NULL OR [Grade] BETWEEN 1 AND 12"));
        b.Property(x => x.Piece).HasMaxLength(150);
        b.Property(x => x.Grade).HasColumnType("tinyint");
        b.HasIndex(x => new { x.EventId, x.StudentId }).IsUnique().HasDatabaseName("UQ_EventParticipants_Event_Student");
        b.HasOne(x => x.Event).WithMany(e => e.Participants).HasForeignKey(x => x.EventId)
            .OnDelete(DeleteBehavior.Cascade).HasConstraintName("FK_EventParticipants_Events");
        // Участь і оцінка — навчальний факт: учня з історією виступів видалити не можна (NO ACTION)
        b.HasOne(x => x.Student).WithMany(s => s.Participations).HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_EventParticipants_Students");
        // Складений FK: запис має належати тому самому учню; запис з участю видалити не можна
        b.HasOne(x => x.Enrollment).WithMany(e => e.Participations)
            .HasForeignKey(x => new { x.EnrollmentId, x.StudentId }).HasPrincipalKey(e => new { e.Id, e.StudentId })
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_EventParticipants_Enrollments");
    }
}

public class AuditLogConfig : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.ToTable("AuditLog", t => t.HasCheckConstraint("CK_AuditLog_Action", "[Action] IN ('Create', 'Update', 'Delete')"));
        b.Property(x => x.UserName).HasMaxLength(256).IsRequired();
        b.Property(x => x.Action).HasMaxLength(10).IsUnicode(false).IsRequired();
        b.Property(x => x.EntityName).HasMaxLength(100).IsRequired();
        b.Property(x => x.EntityId).HasMaxLength(50).IsRequired();
        b.Property(x => x.CreatedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");
        b.HasIndex(x => x.CreatedAt).HasDatabaseName("IX_AuditLog_CreatedAt");
    }
}

public class AppUserConfig : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> b)
    {
        b.Property(x => x.DisplayName).HasMaxLength(100);
        b.HasIndex(x => x.TeacherId).IsUnique().HasFilter("[TeacherId] IS NOT NULL").HasDatabaseName("UQ_AspNetUsers_TeacherId");
        b.HasOne(x => x.Teacher).WithMany().HasForeignKey(x => x.TeacherId)
            .OnDelete(DeleteBehavior.SetNull).HasConstraintName("FK_AspNetUsers_Teachers");
    }
}

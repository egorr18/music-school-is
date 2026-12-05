using System.ComponentModel.DataAnnotations;

namespace MusicSchool.Web.Models;

// Сутності предметної області «Музична школа».
// Атрибути [Required], [StringLength], [Range], [RegularExpression] дають валідацію форм
// на клієнті й сервері. Ті самі правила дублюються обмеженнями в БД (див. Data/Configurations),
// тому некоректні дані не потраплять у базу навіть в обхід інтерфейсу.

/// <summary>Відділ школи (фортепіанний, струнний…).</summary>
public class Department
{
    public int Id { get; set; }

    [Display(Name = "Назва відділу")]
    [Required(ErrorMessage = "Вкажіть назву відділу")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Назва: від 2 до 50 символів")]
    public string Name { get; set; } = "";

    public List<Teacher> Teachers { get; set; } = [];
}

/// <summary>Викладач.</summary>
public class Teacher
{
    public int Id { get; set; }

    [Display(Name = "ПІБ")]
    [Required(ErrorMessage = "Вкажіть ПІБ")]
    [StringLength(100, MinimumLength = 5, ErrorMessage = "ПІБ: від 5 до 100 символів")]
    public string FullName { get; set; } = "";

    [Display(Name = "Телефон")]
    [Required(ErrorMessage = "Вкажіть телефон")]
    [RegularExpression(@"^\+380\d{9}$", ErrorMessage = "Формат: +380XXXXXXXXX")]
    public string Phone { get; set; } = "";

    [Display(Name = "E-mail")]
    [EmailAddress(ErrorMessage = "Некоректний e-mail")]
    [StringLength(100)]
    public string? Email { get; set; }

    [Display(Name = "Дата прийому")]
    [Required(ErrorMessage = "Вкажіть дату прийому")]
    public DateOnly HireDate { get; set; }

    [Display(Name = "Ставка, грн/міс")]
    [Range(1000, 200000, ErrorMessage = "Ставка: від 1 000 до 200 000 грн")]
    public decimal Salary { get; set; }

    [Display(Name = "Відділ")]
    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }

    /// <summary>Версія рядка для оптимістичного блокування.</summary>
    [Timestamp]
    public byte[] RowVersion { get; set; } = [];

    public List<Enrollment> Enrollments { get; set; } = [];
}

/// <summary>Музичний інструмент (або вокал).</summary>
public class Instrument
{
    public int Id { get; set; }

    [Display(Name = "Назва")]
    [Required(ErrorMessage = "Вкажіть назву")]
    [StringLength(50, MinimumLength = 2)]
    public string Name { get; set; } = "";

    [Display(Name = "Категорія")]
    [Required(ErrorMessage = "Оберіть категорію")]
    public string Category { get; set; } = "";

    /// <summary>Для занять потрібна аудиторія з фортепіано (бізнес-правило 3).</summary>
    [Display(Name = "Потрібне фортепіано")]
    public bool RequiresPiano { get; set; }

    public List<Course> Courses { get; set; } = [];
}

/// <summary>Навчальна програма (курс) з конкретного інструмента.</summary>
public class Course
{
    public int Id { get; set; }

    [Display(Name = "Назва програми")]
    [Required(ErrorMessage = "Вкажіть назву")]
    [StringLength(100, MinimumLength = 3)]
    public string Name { get; set; } = "";

    [Display(Name = "Інструмент")]
    [Range(1, int.MaxValue, ErrorMessage = "Оберіть інструмент")]
    public int InstrumentId { get; set; }
    public Instrument? Instrument { get; set; }

    [Display(Name = "Тривалість, років")]
    [Range(1, 8, ErrorMessage = "Тривалість: від 1 до 8 років")]
    public int DurationYears { get; set; }

    [Display(Name = "Оплата, грн/міс")]
    [Range(0, 50000, ErrorMessage = "Оплата: від 0 до 50 000 грн")]
    public decimal MonthlyFee { get; set; }

    public List<Enrollment> Enrollments { get; set; } = [];
}

/// <summary>Учень.</summary>
public class Student : IValidatableObject
{
    public int Id { get; set; }

    [Display(Name = "ПІБ")]
    [Required(ErrorMessage = "Вкажіть ПІБ")]
    [StringLength(100, MinimumLength = 5, ErrorMessage = "ПІБ: від 5 до 100 символів")]
    public string FullName { get; set; } = "";

    [Display(Name = "Дата народження")]
    [Required(ErrorMessage = "Вкажіть дату народження")]
    public DateOnly BirthDate { get; set; }

    [Display(Name = "Телефон батьків")]
    [Required(ErrorMessage = "Вкажіть телефон")]
    [RegularExpression(@"^\+380\d{9}$", ErrorMessage = "Формат: +380XXXXXXXXX")]
    public string ParentPhone { get; set; } = "";

    [Display(Name = "Дата вступу")]
    [Required(ErrorMessage = "Вкажіть дату вступу")]
    public DateOnly EnrollmentDate { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = [];

    public List<Enrollment> Enrollments { get; set; } = [];
    public List<EventParticipant> Participations { get; set; } = [];

    /// <summary>Бізнес-правило 6: вік на дату вступу від 5 до 18 років.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext ctx)
    {
        if (BirthDate >= EnrollmentDate)
            yield return new("Дата народження має бути раніше дати вступу", [nameof(BirthDate)]);
        else
        {
            var age = Domain.AgeOn(BirthDate, EnrollmentDate);
            if (age < Domain.MinAge || age > Domain.MaxAge)
                yield return new($"На дату вступу учню має бути від {Domain.MinAge} до {Domain.MaxAge} років (зараз {age})", [nameof(BirthDate)]);
        }
        if (EnrollmentDate > DateOnly.FromDateTime(DateTime.Today).AddMonths(6))
            yield return new("Дата вступу не може бути пізніше ніж за пів року від сьогодні", [nameof(EnrollmentDate)]);
    }
}

/// <summary>Аудиторія.</summary>
public class Classroom
{
    public int Id { get; set; }

    [Display(Name = "Номер")]
    [Required(ErrorMessage = "Вкажіть номер")]
    [StringLength(10)]
    [RegularExpression(@"^[0-9A-Za-zА-Яа-яІіЇїЄє\-]{1,10}$", ErrorMessage = "Лише літери, цифри та дефіс")]
    public string Number { get; set; } = "";

    [Display(Name = "Місткість")]
    [Range(1, 100, ErrorMessage = "Місткість: від 1 до 100")]
    public int Capacity { get; set; }

    [Display(Name = "Є фортепіано")]
    public bool HasPiano { get; set; }

    public List<Lesson> Lessons { get; set; } = [];
}

/// <summary>Зарахування учня на програму до викладача (зв'язок M:N учень–програма).</summary>
public class Enrollment
{
    public int Id { get; set; }

    [Display(Name = "Учень")]
    [Range(1, int.MaxValue, ErrorMessage = "Оберіть учня")]
    public int StudentId { get; set; }
    public Student? Student { get; set; }

    [Display(Name = "Програма")]
    [Range(1, int.MaxValue, ErrorMessage = "Оберіть програму")]
    public int CourseId { get; set; }
    public Course? Course { get; set; }

    [Display(Name = "Викладач")]
    public int? TeacherId { get; set; }
    public Teacher? Teacher { get; set; }

    [Display(Name = "Дата початку")]
    [Required]
    public DateOnly StartDate { get; set; }

    [Display(Name = "Статус")]
    [Required]
    public string Status { get; set; } = Domain.EnrollmentStatus.Active;

    public List<Lesson> Lessons { get; set; } = [];
    public List<Payment> Payments { get; set; } = [];
    public List<EventParticipant> Participations { get; set; } = [];
}

/// <summary>Заняття в тижневому розкладі.</summary>
public class Lesson
{
    public int Id { get; set; }

    [Display(Name = "Запис (учень — програма)")]
    [Range(1, int.MaxValue, ErrorMessage = "Оберіть запис")]
    public int EnrollmentId { get; set; }
    public Enrollment? Enrollment { get; set; }

    [Display(Name = "Аудиторія")]
    [Range(1, int.MaxValue, ErrorMessage = "Оберіть аудиторію")]
    public int ClassroomId { get; set; }
    public Classroom? Classroom { get; set; }

    /// <summary>День тижня: 1 — понеділок … 7 — неділя.</summary>
    [Display(Name = "День тижня")]
    [Range(1, 7, ErrorMessage = "Оберіть день тижня")]
    public byte Day { get; set; }

    [Display(Name = "Початок")]
    public TimeOnly StartTime { get; set; }

    [Display(Name = "Тривалість, хв")]
    public int DurationMin { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = [];

    public TimeOnly EndTime => StartTime.AddMinutes(DurationMin);
}

/// <summary>Оплата за місяць навчання.</summary>
public class Payment
{
    public int Id { get; set; }

    [Display(Name = "Запис (учень — програма)")]
    [Range(1, int.MaxValue, ErrorMessage = "Оберіть запис")]
    public int EnrollmentId { get; set; }
    public Enrollment? Enrollment { get; set; }

    [Display(Name = "Сума, грн")]
    [Range(1, 100000, ErrorMessage = "Сума: від 1 до 100 000 грн")]
    public decimal Amount { get; set; }

    [Display(Name = "Дата оплати")]
    [Required]
    public DateOnly PaymentDate { get; set; }

    /// <summary>Місяць, за який внесено оплату (завжди перше число місяця).</summary>
    [Display(Name = "За місяць")]
    [Required]
    public DateOnly PeriodMonth { get; set; }

    [Display(Name = "Спосіб оплати")]
    [Required(ErrorMessage = "Оберіть спосіб оплати")]
    public string Method { get; set; } = "";
}

/// <summary>Подія: концерт, іспит або конкурс.</summary>
public class SchoolEvent
{
    public int Id { get; set; }

    [Display(Name = "Назва")]
    [Required(ErrorMessage = "Вкажіть назву")]
    [StringLength(150, MinimumLength = 3)]
    public string Title { get; set; } = "";

    [Display(Name = "Тип")]
    [Required]
    public string Type { get; set; } = Domain.EventType.Concert;

    [Display(Name = "Дата і час")]
    public DateTime EventDate { get; set; }

    [Display(Name = "Аудиторія")]
    public int? ClassroomId { get; set; }
    public Classroom? Classroom { get; set; }

    public List<EventParticipant> Participants { get; set; } = [];
}

/// <summary>Участь учня в події з оцінкою.</summary>
public class EventParticipant
{
    public int Id { get; set; }

    public int EventId { get; set; }
    public SchoolEvent? Event { get; set; }

    [Display(Name = "Учень")]
    [Range(1, int.MaxValue, ErrorMessage = "Оберіть учня")]
    public int StudentId { get; set; }
    public Student? Student { get; set; }

    /// <summary>
    /// Навчальний запис (програма + викладач), за яким учень виступає. Визначає, хто з викладачів
    /// може виставити оцінку і до якої програми вона належить у звіті успішності.
    /// Складений FK (EnrollmentId, StudentId) гарантує на рівні БД, що запис належить саме цьому учню.
    /// NULL — стара участь без програми, потребує ручної звірки адміністратором.
    /// </summary>
    [Display(Name = "Програма")]
    public int? EnrollmentId { get; set; }
    public Enrollment? Enrollment { get; set; }

    [Display(Name = "Твір")]
    [StringLength(150)]
    public string? Piece { get; set; }

    [Display(Name = "Оцінка (1–12)")]
    [Range(1, 12, ErrorMessage = "Оцінка: від 1 до 12")]
    public byte? Grade { get; set; }
}

/// <summary>Запис журналу змін (хто, що і коли змінив).</summary>
public class AuditLog
{
    public long Id { get; set; }
    public string UserName { get; set; } = "";
    public string Action { get; set; } = "";
    public string EntityName { get; set; } = "";
    public string EntityId { get; set; } = "";
    public string? ChangesJson { get; set; }
    public DateTime CreatedAt { get; set; }
}

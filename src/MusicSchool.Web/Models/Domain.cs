namespace MusicSchool.Web.Models;

/// <summary>
/// Допустимі значення текстових полів-довідників.
/// Ті самі значення перевіряє CHECK-обмеження в БД, тож список тримаємо в одному місці.
/// </summary>
public static class Domain
{
    public static readonly string[] InstrumentCategories = ["клавішні", "струнні", "духові", "ударні", "вокал"];

    public static class EnrollmentStatus
    {
        public const string Active = "навчається";
        public const string Finished = "завершив";
        public const string Paused = "призупинено";
        public static readonly string[] All = [Active, Finished, Paused];
        /// <summary>Чинні записи: викладач має доступ до учня лише за такими записами.</summary>
        public static bool IsCurrent(string status) => status is Active or Paused;
    }

    public static readonly string[] PaymentMethods = ["готівка", "картка", "переказ"];

    public static class EventType
    {
        public const string Concert = "концерт";
        public const string Exam = "іспит";
        public const string Contest = "конкурс";
        public static readonly string[] All = [Concert, Exam, Contest];
        /// <summary>Типи подій, за які виставляють оцінку (бізнес-правило 7).</summary>
        public static readonly string[] Graded = [Exam, Contest];
    }

    public static readonly int[] LessonDurations = [30, 45, 60, 90];

    public static readonly string[] DayNames = ["", "Понеділок", "Вівторок", "Середа", "Четвер", "П'ятниця", "Субота", "Неділя"];
    public static readonly string[] DayShort = ["", "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Нд"];

    public static class Roles
    {
        public const string Admin = "Admin";
        public const string Teacher = "Teacher";
    }

    /// <summary>Межі навчального дня (CHECK у таблиці Lessons).</summary>
    public static readonly TimeOnly DayStart = new(8, 0);
    public static readonly TimeOnly DayEnd = new(20, 0);

    /// <summary>Допустимий вік учня на дату вступу (бізнес-правило 6).</summary>
    public const int MinAge = 5;
    public const int MaxAge = 18;

    public static int AgeOn(DateOnly birth, DateOnly date)
    {
        var age = date.Year - birth.Year;
        if (birth > date.AddYears(-age)) age--;
        return age;
    }
}

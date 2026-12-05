using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace MusicSchool.Web.Infrastructure;

/// <summary>
/// Перекладає помилки СУБД у зрозумілі користувачу повідомлення.
/// Шукаємо ім'я обмеження (UQ_, CK_, FK_) у тексті помилки SQL Server і підставляємо
/// людський опис. Технічні подробиці (stack trace) користувач ніколи не бачить.
/// </summary>
public static class DbErrorTranslator
{
    private static readonly Dictionary<string, string> Messages = new(StringComparer.OrdinalIgnoreCase)
    {
        ["UQ_Departments_Name"] = "Відділ з такою назвою вже існує.",
        ["UQ_Teachers_Phone"] = "Викладач з таким телефоном уже є в системі.",
        ["UQ_Teachers_Email"] = "Викладач з таким e-mail уже є в системі.",
        ["UQ_Instruments_Name"] = "Інструмент з такою назвою вже існує.",
        ["UQ_Courses_Name_Instrument"] = "Програма з такою назвою для цього інструмента вже існує.",
        ["UQ_Classrooms_Number"] = "Аудиторія з таким номером уже існує.",
        ["UQ_Enrollments_Student_Course"] = "Учень уже записаний на цю програму.",
        ["UQ_Lessons_Room_Day_Time"] = "Аудиторія вже зайнята в цей день і час.",
        ["UQ_Payments_Enrollment_Month"] = "За цей місяць оплату вже внесено.",
        ["UQ_EventParticipants_Event_Student"] = "Учень уже бере участь у цій події.",
        ["CK_Teachers_Phone"] = "Телефон має бути у форматі +380XXXXXXXXX.",
        ["CK_Students_Phone"] = "Телефон має бути у форматі +380XXXXXXXXX.",
        ["CK_Teachers_Email"] = "Некоректний e-mail.",
        ["CK_Teachers_Salary"] = "Ставка має бути більшою за нуль.",
        ["CK_Students_Age"] = "На дату вступу учню має бути від 5 до 18 років.",
        ["CK_Courses_Duration"] = "Тривалість програми: від 1 до 8 років.",
        ["CK_Courses_Fee"] = "Оплата не може бути від'ємною.",
        ["CK_Classrooms_Capacity"] = "Місткість аудиторії: від 1 до 100.",
        ["CK_Lessons_Time"] = "Заняття має проходити з 08:00 до 20:00.",
        ["CK_Lessons_Duration"] = "Тривалість заняття: 30, 45, 60 або 90 хвилин.",
        ["CK_Lessons_Day"] = "Некоректний день тижня.",
        ["CK_Payments_Amount"] = "Сума оплати має бути більшою за нуль.",
        ["CK_Payments_PeriodMonth"] = "Місяць оплати має бути першим числом місяця.",
        ["CK_EventParticipants_Grade"] = "Оцінка: від 1 до 12.",
        ["FK_Courses_Instruments"] = "Неможливо видалити: за цим інструментом є навчальні програми.",
        ["FK_Enrollments_Courses"] = "Неможливо видалити: на цю програму записані учні.",
        ["FK_Lessons_Classrooms"] = "Неможливо видалити: в аудиторії є заняття за розкладом.",
        ["FK_Payments_Enrollments"] = "Неможливо видалити: за записом є оплати (фінансова історія зберігається). Змініть статус запису на «завершив».",
        ["FK_EventParticipants_Students"] = "Неможливо видалити: учень має історію виступів і оцінок. Змініть статус його записів на «завершив».",
        ["FK_EventParticipants_Enrollments"] = "Операцію відхилено: участь у події можна прив'язати лише до запису цього самого учня.",
    };

    /// <summary>Ті самі FK, але порушені під час видалення (DELETE): пояснюємо, чому не можна видалити.</summary>
    private static readonly Dictionary<string, string> DeleteMessages = new(StringComparer.OrdinalIgnoreCase)
    {
        ["FK_EventParticipants_Enrollments"] = "Неможливо видалити: за записом є участь у подіях з оцінками (навчальна історія зберігається). Змініть статус запису на «завершив».",
    };

    public static string Translate(DbUpdateException ex)
    {
        if (ex is DbUpdateConcurrencyException)
            return "Запис щойно змінив інший користувач. Оновіть сторінку й повторіть дію.";

        if (ex.InnerException is SqlException sql)
        {
            if (sql.Message.Contains("DELETE statement", StringComparison.OrdinalIgnoreCase))
                foreach (var (key, msg) in DeleteMessages)
                    if (sql.Message.Contains(key, StringComparison.OrdinalIgnoreCase))
                        return msg;
            foreach (var (key, msg) in Messages)
                if (sql.Message.Contains(key, StringComparison.OrdinalIgnoreCase))
                    return msg;

            return sql.Number switch
            {
                2601 or 2627 => "Такий запис уже існує.",
                547 => "Операцію відхилено: порушено обмеження цілісності даних (пов'язані записи або недопустиме значення).",
                _ => "Не вдалося зберегти зміни в базі даних."
            };
        }
        return "Не вдалося зберегти зміни в базі даних.";
    }
}

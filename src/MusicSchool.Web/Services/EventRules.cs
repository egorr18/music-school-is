using MusicSchool.Web.Models;

namespace MusicSchool.Web.Services;

/// <summary>Бізнес-правило 7: оцінка 1–12 і лише для подій типу «іспит» або «конкурс».</summary>
public static class EventRules
{
    public static string? GradeProblem(string eventType, byte? grade)
    {
        if (grade is null) return null;   // оцінку можна не ставити
        if (!Domain.EventType.Graded.Contains(eventType)) return "Концерт не оцінюється: оцінки виставляються лише за іспити й конкурси.";
        if (grade is < 1 or > 12) return "Оцінка має бути від 1 до 12.";
        return null;
    }
}

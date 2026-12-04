# Інформаційна система «Музична школа»

Курсова робота з дисципліни «Технології проектування та адміністрування баз даних та сховищ даних».
Студент: Король Є.І., група ТЦР-31. Варіант 12, «Музична школа».

**Стек:** ASP.NET Core 8 (Razor Pages), Entity Framework Core 8, MS SQL Server, ASP.NET Core Identity, Bootstrap 5 + htmx, Chart.js, xUnit, GitHub Actions, Docker Compose.

> 🚧 Проєкт у розробці. Вимоги й план лежать у [`docs/`](docs/).

## Структура

```
src/MusicSchool.Web/      вебзастосунок
  Data/                   DbContext, конфігурації Fluent API, сид, міграції
  Models/                 сутності
  Services/               бізнес-правила й звіти
  ViewModels/             DTO форм і фільтрів
  Infrastructure/         аудит, обробка помилок, заголовки безпеки
  Pages/                  Razor Pages за сутностями
tests/MusicSchool.Tests/  xUnit-тести бізнес-правил
db/                       SQL-скрипти: schema.sql, seed.sql, queries.sql
docs/                     вимоги, промт, записка, презентація, матеріали для відео
.github/workflows/        CI
```

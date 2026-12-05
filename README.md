# Інформаційна система «Музична школа»

[![CI](https://github.com/egorr18/music-school-is/actions/workflows/ci.yml/badge.svg)](https://github.com/egorr18/music-school-is/actions/workflows/ci.yml)

Курсова робота з дисципліни «Технології проектування та адміністрування баз даних та сховищ даних».
Студент: Король Є. І., група ТЦР-31. Варіант 12, «Музична школа». Керівник: ст. викладач Гордієнко К. О.

Вебзастосунок для адміністрації та викладачів музичної школи. У ньому ведуться учні, викладачі, програми навчання, тижневий розклад, оплати, концерти й іспити з оцінками. Є звіти з експортом у CSV і журнал змін.

![Дашборд](docs/screenshots/dashboard.jpg)

## Можливості

- **CRUD для 10 сутностей:** учні, викладачі, відділи, інструменти, програми, аудиторії, записи на програми, розклад, оплати, події та учасники.
- **Списки:**
  - пошук і фільтри за кількома критеріями одночасно, без перезавантаження сторінки (htmx), стан фільтрів зберігається в адресі;
  - сортування за колонками й пагінація на рівні БД;
  - на телефоні таблиці перетворюються на картки.
- **Розклад із перевіркою конфліктів наживо:**
  - перетин інтервалів в аудиторії, у викладача та в учня;
  - аудиторія з фортепіано для фортепіанних програм;
  - межі навчального дня 08:00–20:00.
- **8 звітів** (LINQ → SQL) з фільтрами та CSV:
  - розклад;
  - боржники;
  - учні за інструментами;
  - навантаження викладачів;
  - фінанси;
  - успішність;
  - розширений пошук учнів;
  - завантаженість аудиторій.

  Для двох звітів показано SQL, який згенерував EF Core.
- **Дашборд:** KPI, графіки Chart.js, заняття на сьогодні, найближчі події.
- **Ролі.** Адміністратор має повний доступ. Викладач бачить лише учнів зі своїми чинними записами («навчається» або «призупинено»), і тільки свої програми, заняття та виступи. Оплат, боргів і телефону батьків викладач не отримує ні в картці, ні в пошуку, ні в CSV. Оцінку виставляє лише викладач запису, за яким учень виступав. На чужий ID в адресі викладач отримує 403.
- **Журнал змін:** хто, коли і що змінив, з порівнянням «було → стало». Зміна й запис журналу виконуються в одній транзакції. Персональні поля (телефони, e-mail, дата народження, ставка) записуються лише як факт зміни, без значень.
- **Інтерфейс:** темна тема, PWA (можна встановити на телефон), нижня навігація на мобільному, сторінки помилок 403/404/500.

## Стек

| Шар | Технології |
|---|---|
| Вебзастосунок | ASP.NET Core 8, Razor Pages |
| Доступ до даних | Entity Framework Core 8 (Code First, Fluent API, міграції) |
| СКБД | Microsoft SQL Server (Azure SQL Edge у Docker) |
| Автентифікація | ASP.NET Core Identity, ролі Admin / Teacher |
| Інтерфейс | Bootstrap 5, Bootstrap Icons, htmx, Chart.js (усе локально, без CDN) |
| Тести | xUnit: 26 модульних тестів бізнес-правил і головної (EF Core InMemory) + 17 інтеграційних на SQL Server |
| CI / розгортання | GitHub Actions, Docker, Docker Compose |

## Безпека

- **Identity:** пароль щонайменше 8 символів із цифрою, великою й малою літерою; **блокування на 5 хв після 5 невдалих спроб**; rate limiting на сторінці входу (10 запитів на хвилину з однієї IP).
- **Доступ:** усі сторінки закриті за замовчуванням (fallback policy), довідники й фінанси доступні лише адміністратору, діє перевірка володіння записом за ID.
- **CSRF:** anti-forgery token у кожній формі та в htmx-запитах (заголовок `RequestVerificationToken`).
- **SQL-ін'єкції:** лише LINQ і параметризовані запити.
- **XSS:** Razor екранує весь вивід, `Html.Raw` для даних не використовується.
- **Заголовки:** суворий **Content-Security-Policy** без inline-скриптів і стилів, `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`, HSTS.
- **Помилки БД:** порушення UNIQUE, CHECK і FK та конкурентне редагування (RowVersion) перекладаються у зрозумілі повідомлення; stack trace користувач не бачить.
- **Розклад під одночасними змінами:** перевірка конфліктів і запис виконуються в одній транзакції під спільним блокуванням `sp_getapplock`. Два адміністратори не збережуть заняття з перетином одночасно.
- **Історія:** оплати й оцінки захищені зовнішніми ключами (NO ACTION). Учня чи запис з історією видалити не можна, лише завершити.
- **Секрети:** поза репозиторієм (`appsettings.Development.json` і `.env` у `.gitignore`).

## Запуск

### Варіант 1. Docker Compose (найпростіше)

```bash
git clone https://github.com/egorr18/music-school-is.git
cd music-school-is
cp .env.example .env      # задайте паролі в .env
docker compose up --build
```

Відкрийте <http://localhost:8080>. Під час старту автоматично застосовуються міграції та тестові дані: 40 учнів, 10 викладачів, розклад, оплати за 6 місяців, події з оцінками.

Тестові акаунти: `admin@musicschool.local` і `teacher@musicschool.local`. Паролі задаються у `.env` (`ADMIN_PASSWORD`, `TEACHER_PASSWORD`).

### Варіант 2. Локально (.NET 8 SDK + SQL Server)

1. Скопіюйте `src/MusicSchool.Web/appsettings.Example.json` у `src/MusicSchool.Web/appsettings.Development.json` і вкажіть рядок підключення та паролі тестових акаунтів.
2. Запустіть:

```bash
dotnet run --project src/MusicSchool.Web
```

Тести:

```bash
dotnet test
```

Інтеграційні тести потребують SQL Server. Задайте рядок підключення до сервера (без бази) у змінній `MUSICSCHOOL_TEST_SQL`, наприклад `Server=localhost,1433;User Id=sa;Password=...;TrustServerCertificate=True`. Кожен клас тестів створює й видаляє власну тимчасову БД. Без змінної ці тести пропускаються. У GitHub Actions вони запускаються на контейнері SQL Server 2022.

### SQL-скрипти

Каталог [`db/`](db/) містить скрипти, які запускаються на чистому SQL Server (SSMS, Azure Data Studio або `sqlcmd`):

- `schema.sql` створює базу, таблиці й усі обмеження (згенеровано з моделі EF Core);
- `seed.sql` заповнює тестові дані;
- `queries.sql` містить SQL-версії 8 інформаційних запитів і контрольний запит 6а (кожна оцінка належить рівно одній програмі).

## ER-діаграма

```mermaid
erDiagram
    Departments ||--o{ Teachers : "має"
    Instruments ||--o{ Courses : "викладається в"
    Students ||--o{ Enrollments : "записується"
    Courses ||--o{ Enrollments : "містить"
    Teachers |o--o{ Enrollments : "веде"
    Enrollments ||--o{ Lessons : "має заняття"
    Classrooms ||--o{ Lessons : "приймає"
    Enrollments ||--o{ Payments : "оплачується"
    Classrooms |o--o{ Events : "проводиться в"
    Events ||--o{ EventParticipants : "має учасників"
    Students ||--o{ EventParticipants : "бере участь"
    Enrollments |o--o{ EventParticipants : "виступ за програмою"

    Departments {
        int Id PK
        nvarchar Name UK
    }
    Teachers {
        int Id PK
        nvarchar FullName
        varchar Phone UK
        nvarchar Email UK
        date HireDate
        decimal Salary
        int DepartmentId FK
        rowversion RowVersion
    }
    Instruments {
        int Id PK
        nvarchar Name UK
        nvarchar Category
        bit RequiresPiano
    }
    Courses {
        int Id PK
        nvarchar Name
        int InstrumentId FK
        int DurationYears
        decimal MonthlyFee
    }
    Students {
        int Id PK
        nvarchar FullName
        date BirthDate
        varchar ParentPhone
        date EnrollmentDate
        rowversion RowVersion
    }
    Classrooms {
        int Id PK
        nvarchar Number UK
        int Capacity
        bit HasPiano
    }
    Enrollments {
        int Id PK
        int StudentId FK
        int CourseId FK
        int TeacherId FK
        date StartDate
        nvarchar Status
    }
    Lessons {
        int Id PK
        int EnrollmentId FK
        int ClassroomId FK
        tinyint DayOfWeek
        time StartTime
        int DurationMin
        rowversion RowVersion
    }
    Payments {
        int Id PK
        int EnrollmentId FK
        decimal Amount
        date PaymentDate
        date PeriodMonth
        nvarchar Method
    }
    Events {
        int Id PK
        nvarchar Title
        nvarchar Type
        datetime2 EventDate
        int ClassroomId FK
    }
    EventParticipants {
        int Id PK
        int EventId FK
        int StudentId FK
        int EnrollmentId FK
        nvarchar Piece
        tinyint Grade
    }
```

Також є службові таблиці ASP.NET Core Identity (`AspNetUsers`, `AspNetRoles`…) і `AuditLog` (журнал змін).

## Бізнес-правила

1. Аудиторія не може мати два заняття, що перетинаються в часі (перевіряється інтервал, а не лише збіг початку).
2. Викладач не може вести два заняття одночасно; учень теж не може бути на двох заняттях одночасно.
3. Заняття з інструмента, що потребує фортепіано, ставиться лише в аудиторію з фортепіано.
4. Учень не може бути записаний на одну програму двічі (UNIQUE).
5. Оплата приймається лише за записом «навчається» або «призупинено». Одна оплата за місяць на запис, сума не менша за місячний тариф програми.
6. Вік учня на дату вступу від 5 до 18 років (CHECK у БД і валідація у формі).
7. Оцінка 1–12, лише для подій «іспит» або «конкурс». Участь прив'язана до запису учня (складений FK `(EnrollmentId, StudentId)`). Оцінку ставить викладач цього запису, і у звіті вона рахується один раз, за своєю програмою.
8. Видалення викладача не видаляє учнів: у записах `TeacherId` стає NULL, система попереджає про це.
9. Боржник — учень без оплати за поточний місяць хоча б за одним активним записом.
10. Учня або запис з оплатами чи оцінками видалити не можна (FK NO ACTION), щоб зберегти фінансову й навчальну історію. Такий запис переводять у статус «завершив».

## Скріншоти

| ПК | Телефон |
|---|---|
| ![Розклад](docs/screenshots/schedule.jpg) | ![Учні на телефоні](docs/screenshots/mobile-students.jpg) |
| ![Конфлікт розкладу](docs/screenshots/conflict.jpg) | ![Дашборд на телефоні](docs/screenshots/mobile-dashboard.jpg) |

## Структура

```
src/MusicSchool.Web/      вебзастосунок
  Data/                   DbContext, конфігурації Fluent API, сид, міграції
  Models/                 сутності та довідкові значення
  Services/               бізнес-правила (розклад, оплати, оцінки), звіти, наслідки видалення
  ViewModels/             DTO фільтрів і модальних вікон
  Infrastructure/         базові класи сторінок, переклад помилок БД, заголовки безпеки, CSV
  Pages/                  Razor Pages за сутностями
tests/MusicSchool.Tests/  xUnit-тести бізнес-правил
db/                       schema.sql, seed.sql, queries.sql
docs/                     вимоги, записка, презентація, матеріали для відеозахисту
```

## Документи курсової

- [Пояснювальна записка (.docx)](docs/report/Король_ТЦР-31_КР_Музична_школа.docx) — генерується скриптом `docs/report/build/build.js`
- [Презентація (.pptx)](docs/presentation/Король_ТЦР-31_Презентація_Музична_школа.pptx) — генерується скриптом `docs/presentation/build/deck.js`
- [Сценарій відеозахисту](docs/video/СЦЕНАРІЙ_ВІДЕОЗАХИСТУ.md)

## Ліцензія

MIT

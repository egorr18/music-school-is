using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MusicSchool.Web.Models;

namespace MusicSchool.Web.Data.Seed;

/// <summary>
/// Наповнення БД тестовими даними. Ідемпотентне: якщо дані вже є, нічого не робить.
/// Генератор випадкових чисел має фіксоване зерно, тож дані щоразу однакові.
/// Дати рахуються від поточного місяця, щоб звіти (боржники, надходження) завжди були змістовні.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider sp, IConfiguration config, ILogger logger)
    {
        var db = sp.GetRequiredService<AppDbContext>();
        if (!await db.Departments.AnyAsync())
        {
            db.AuditEnabled = false;
            await SeedDomainAsync(db);
            db.AuditEnabled = true;
            logger.LogInformation("Тестові дані додано");
        }
        await SeedUsersAsync(sp, db, config, logger);
    }

    private static async Task SeedDomainAsync(AppDbContext db)
    {
        var rnd = new Random(12);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var thisMonth = new DateOnly(today.Year, today.Month, 1);

        var deps = new[]
        {
            "Фортепіанний відділ", "Струнний відділ", "Відділ духових інструментів",
            "Відділ ударних інструментів", "Вокальний відділ", "Відділ теорії музики"
        }.Select(n => new Department { Name = n }).ToList();
        db.Departments.AddRange(deps);

        var instruments = new List<Instrument>
        {
            new() { Name = "Фортепіано", Category = "клавішні", RequiresPiano = true },
            new() { Name = "Синтезатор", Category = "клавішні" },
            new() { Name = "Скрипка", Category = "струнні" },
            new() { Name = "Віолончель", Category = "струнні" },
            new() { Name = "Класична гітара", Category = "струнні" },
            new() { Name = "Бандура", Category = "струнні" },
            new() { Name = "Флейта", Category = "духові" },
            new() { Name = "Саксофон", Category = "духові" },
            new() { Name = "Ударна установка", Category = "ударні" },
            new() { Name = "Академічний вокал", Category = "вокал", RequiresPiano = true },
        };
        db.Instruments.AddRange(instruments);
        Instrument I(string name) => instruments.First(i => i.Name == name);

        var courses = new List<Course>
        {
            new() { Name = "Фортепіано. Підготовчий клас", Instrument = I("Фортепіано"), DurationYears = 1, MonthlyFee = 900 },
            new() { Name = "Фортепіано. Базовий курс", Instrument = I("Фортепіано"), DurationYears = 7, MonthlyFee = 1300 },
            new() { Name = "Електронна музика", Instrument = I("Синтезатор"), DurationYears = 3, MonthlyFee = 1250 },
            new() { Name = "Скрипка. Базовий курс", Instrument = I("Скрипка"), DurationYears = 7, MonthlyFee = 1200 },
            new() { Name = "Віолончель", Instrument = I("Віолончель"), DurationYears = 7, MonthlyFee = 1200 },
            new() { Name = "Класична гітара", Instrument = I("Класична гітара"), DurationYears = 5, MonthlyFee = 1100 },
            new() { Name = "Бандура", Instrument = I("Бандура"), DurationYears = 7, MonthlyFee = 1000 },
            new() { Name = "Флейта", Instrument = I("Флейта"), DurationYears = 5, MonthlyFee = 1050 },
            new() { Name = "Саксофон. Джаз", Instrument = I("Саксофон"), DurationYears = 4, MonthlyFee = 1400 },
            new() { Name = "Ударні інструменти", Instrument = I("Ударна установка"), DurationYears = 4, MonthlyFee = 1150 },
            new() { Name = "Академічний спів", Instrument = I("Академічний вокал"), DurationYears = 6, MonthlyFee = 1250 },
            new() { Name = "Естрадний вокал", Instrument = I("Академічний вокал"), DurationYears = 4, MonthlyFee = 1350 },
        };
        db.Courses.AddRange(courses);

        // Викладач і програми, які він веде
        var teachers = new List<(Teacher T, string[] Courses)>
        {
            (new() { FullName = "Коваленко Ірина Петрівна", Phone = "+380671112233", Email = "kovalenko@musicschool.ua", HireDate = new(2015, 9, 1), Salary = 21500, Department = deps[0] },
                ["Фортепіано. Підготовчий клас", "Фортепіано. Базовий курс"]),
            (new() { FullName = "Ткаченко Наталія Юріївна", Phone = "+380665556677", Email = "tkachenko@musicschool.ua", HireDate = new(2019, 9, 1), Salary = 19100, Department = deps[0] },
                ["Фортепіано. Базовий курс", "Електронна музика"]),
            (new() { FullName = "Шевчук Андрій Миколайович", Phone = "+380502223344", Email = "shevchuk@musicschool.ua", HireDate = new(2018, 9, 1), Salary = 18200, Department = deps[1] },
                ["Скрипка. Базовий курс", "Віолончель"]),
            (new() { FullName = "Олійник Дмитро Ігорович", Phone = "+380936667788", Email = null, HireDate = new(2022, 9, 1), Salary = 16300, Department = deps[1] },
                ["Класична гітара"]),
            (new() { FullName = "Гнатюк Оксана Степанівна", Phone = "+380671239876", Email = "hnatiuk@musicschool.ua", HireDate = new(2010, 9, 1), Salary = 22800, Department = deps[1] },
                ["Бандура"]),
            (new() { FullName = "Мельник Сергій Олегович", Phone = "+380974445566", Email = "melnyk@musicschool.ua", HireDate = new(2020, 1, 15), Salary = 17400, Department = deps[2] },
                ["Флейта", "Саксофон. Джаз"]),
            (new() { FullName = "Литвин Ярослав Павлович", Phone = "+380633219988", Email = "lytvyn@musicschool.ua", HireDate = new(2021, 9, 1), Salary = 16900, Department = deps[3] },
                ["Ударні інструменти"]),
            (new() { FullName = "Бондар Олена Василівна", Phone = "+380633334455", Email = "bondar@musicschool.ua", HireDate = new(2012, 9, 1), Salary = 21800, Department = deps[4] },
                ["Академічний спів"]),
            (new() { FullName = "Романенко Вікторія Андріївна", Phone = "+380507778899", Email = "romanenko@musicschool.ua", HireDate = new(2023, 9, 1), Salary = 15800, Department = deps[4] },
                ["Естрадний вокал"]),
            (new() { FullName = "Кравчук Тарас Богданович", Phone = "+380679990011", Email = "kravchuk@musicschool.ua", HireDate = new(2016, 9, 1), Salary = 18700, Department = deps[5] },
                []),
        };
        db.Teachers.AddRange(teachers.Select(t => t.T));

        var rooms = new List<Classroom>
        {
            new() { Number = "101", Capacity = 4, HasPiano = true }, new() { Number = "102", Capacity = 4, HasPiano = true },
            new() { Number = "103", Capacity = 6, HasPiano = true }, new() { Number = "201", Capacity = 6 },
            new() { Number = "202", Capacity = 8 }, new() { Number = "203", Capacity = 10 },
            new() { Number = "301", Capacity = 12, HasPiano = true }, new() { Number = "Зала", Capacity = 80, HasPiano = true },
        };
        db.Classrooms.AddRange(rooms);

        string[] surnames = ["Литвиненко", "Гончаренко", "Кравець", "Савчук", "Поліщук", "Руденко", "Захарченко", "Ярошенко",
            "Марченко", "Бойко", "Ковальчук", "Онищенко", "Петренко", "Демченко", "Лисенко", "Мороз", "Павленко", "Сидоренко",
            "Тимошенко", "Федоренко", "Харченко", "Чорновол", "Шаповал", "Яковенко", "Остапчук", "Головко", "Дмитренко", "Ігнатенко",
            "Кушнір", "Левченко", "Мазур", "Нестеренко", "Олексієнко", "Прокопенко", "Рибак", "Семенко", "Ткачук", "Усенко",
            "Филипенко", "Цимбалюк"];
        string[] girls = ["Марія", "Софія", "Анна", "Вероніка", "Дарина", "Ольга", "Злата", "Катерина", "Мілана", "Аліса", "Христина", "Поліна"];
        string[] boys = ["Максим", "Артем", "Богдан", "Олег", "Матвій", "Назар", "Іван", "Тимофій", "Данило", "Марко", "Остап", "Святослав"];

        var students = new List<Student>();
        for (var i = 0; i < 40; i++)
        {
            var girl = i % 2 == 0;
            var name = $"{surnames[i]} {(girl ? girls[rnd.Next(girls.Length)] : boys[rnd.Next(boys.Length)])}";
            var enr = new DateOnly(today.Year - rnd.Next(0, 5), 9, 1);
            if (enr > today) enr = enr.AddYears(-1);
            var birth = enr.AddYears(-rnd.Next(6, 14)).AddDays(-rnd.Next(0, 360));
            students.Add(new Student
            {
                FullName = name,
                BirthDate = birth,
                ParentPhone = $"+3806{rnd.Next(3, 8)}{rnd.Next(1000000, 9999999)}",
                EnrollmentDate = enr
            });
        }
        db.Students.AddRange(students);

        // Записи на програми: кожен учень має 1–2 програми
        var enrollments = new List<Enrollment>();
        foreach (var s in students)
        {
            var count = rnd.NextDouble() < 0.35 ? 2 : 1;
            var picked = courses.OrderBy(_ => rnd.Next()).Take(count);
            foreach (var c in picked)
            {
                var candidates = teachers.Where(t => t.Courses.Contains(c.Name)).Select(t => t.T).ToList();
                var r = rnd.NextDouble();
                enrollments.Add(new Enrollment
                {
                    Student = s,
                    Course = c,
                    Teacher = candidates[rnd.Next(candidates.Count)],
                    StartDate = s.EnrollmentDate,
                    Status = r < 0.82 ? Domain.EnrollmentStatus.Active : r < 0.92 ? Domain.EnrollmentStatus.Paused : Domain.EnrollmentStatus.Finished
                });
            }
        }
        db.Enrollments.AddRange(enrollments);

        // Розклад: 2 заняття на тиждень для активних записів, без перетинів аудиторій і викладачів
        var lessons = new List<Lesson>();
        bool Overlaps(Lesson a, byte day, TimeOnly start, int dur) =>
            a.Day == day && a.StartTime < start.AddMinutes(dur) && start < a.StartTime.AddMinutes(a.DurationMin);

        foreach (var e in enrollments.Where(e => e.Status == Domain.EnrollmentStatus.Active))
        {
            var needPiano = e.Course!.Instrument!.RequiresPiano;
            var dur = e.Course.Name.Contains("Підготовчий") ? 30 : rnd.NextDouble() < 0.7 ? 45 : 60;
            var placed = 0;
            for (var attempt = 0; attempt < 200 && placed < 2; attempt++)
            {
                var day = (byte)rnd.Next(1, 7); // пн–сб
                var start = new TimeOnly(rnd.Next(13, 19), rnd.Next(0, 2) * 30);
                if (start.AddMinutes(dur) > Domain.DayEnd) continue;
                var room = rooms[rnd.Next(rooms.Count - 1)]; // зала для подій
                if (needPiano && !room.HasPiano) continue;
                if (lessons.Any(l => l.Classroom == room && Overlaps(l, day, start, dur))) continue;
                if (lessons.Any(l => l.Enrollment!.Teacher == e.Teacher && Overlaps(l, day, start, dur))) continue;
                if (lessons.Any(l => l.Enrollment!.Student == e.Student && Overlaps(l, day, start, dur))) continue;
                if (lessons.Any(l => l.Enrollment == e && l.Day == day)) continue;
                lessons.Add(new Lesson { Enrollment = e, Classroom = room, Day = day, StartTime = start, DurationMin = dur });
                placed++;
            }
        }
        db.Lessons.AddRange(lessons);

        // Оплати за останні 6 місяців; частина учнів не оплатила поточний місяць (боржники)
        string[] methods = Domain.PaymentMethods;
        foreach (var e in enrollments.Where(e => e.Status != Domain.EnrollmentStatus.Finished))
        {
            for (var m = 5; m >= 0; m--)
            {
                var period = thisMonth.AddMonths(-m);
                if (period < new DateOnly(e.StartDate.Year, e.StartDate.Month, 1)) continue;
                if (m == 0 && rnd.NextDouble() < 0.3) continue;   // ще не оплатив поточний місяць
                if (m > 0 && rnd.NextDouble() < 0.05) continue;   // рідкісний пропуск у минулому
                var payDay = period.AddDays(rnd.Next(0, 12));
                if (payDay > today) payDay = today;
                db.Payments.Add(new Payment
                {
                    Enrollment = e,
                    PeriodMonth = period,
                    PaymentDate = payDay,
                    Amount = e.Course!.MonthlyFee,
                    Method = methods[rnd.Next(methods.Length)]
                });
            }
        }

        // Події: два минулі іспити з оцінками, концерт і майбутній конкурс
        var hall = rooms.Last();
        var events = new List<SchoolEvent>
        {
            new() { Title = "Осінній технічний залік", Type = Domain.EventType.Exam, EventDate = DateTime.Today.AddDays(-50).Date.AddHours(15), Classroom = rooms[6] },
            new() { Title = "Академічний концерт першого семестру", Type = Domain.EventType.Concert, EventDate = DateTime.Today.AddDays(-20).Date.AddHours(17), Classroom = hall },
            new() { Title = "Іспит з фаху (І семестр)", Type = Domain.EventType.Exam, EventDate = DateTime.Today.AddDays(-5).Date.AddHours(14), Classroom = rooms[6] },
            new() { Title = "Конкурс «Юні віртуози»", Type = Domain.EventType.Contest, EventDate = DateTime.Today.AddDays(14).Date.AddHours(12), Classroom = hall },
        };
        db.Events.AddRange(events);
        string[] pieces = ["Й. С. Бах. Прелюдія до мінор", "М. Лисенко. Елегія", "В. А. Моцарт. Соната до мажор", "Українська народна пісня «Ой у гаю»",
            "Ф. Шопен. Вальс ля мінор", "А. Вівальді. Концерт соль мажор", "М. Скорик. Мелодія", "Етюд № 3"];
        foreach (var ev in events)
        {
            var graded = Domain.EventType.Graded.Contains(ev.Type) && ev.EventDate < DateTime.Now;
            // Учасник виступає за конкретним чинним записом (програма + викладач); один учень — одна участь у події
            foreach (var e in enrollments.Where(e => Domain.EnrollmentStatus.IsCurrent(e.Status)).OrderBy(_ => rnd.Next())
                         .DistinctBy(e => e.Student).Take(rnd.Next(8, 14)))
                ev.Participants.Add(new EventParticipant
                {
                    Student = e.Student,
                    Enrollment = e,
                    Piece = pieces[rnd.Next(pieces.Length)],
                    Grade = graded ? (byte)rnd.Next(6, 13) : null
                });
        }

        await db.SaveChangesAsync();
    }

    private static async Task SeedUsersAsync(IServiceProvider sp, AppDbContext db, IConfiguration config, ILogger logger)
    {
        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var r in new[] { Domain.Roles.Admin, Domain.Roles.Teacher })
            if (!await roles.RoleExistsAsync(r))
                await roles.CreateAsync(new IdentityRole(r));

        var users = sp.GetRequiredService<UserManager<AppUser>>();
        var teacher = await db.Teachers.OrderBy(t => t.Id).FirstOrDefaultAsync();
        await EnsureUser(users, config["Seed:AdminEmail"], config["Seed:AdminPassword"], "Адміністратор", Domain.Roles.Admin, null, logger);
        await EnsureUser(users, config["Seed:TeacherEmail"], config["Seed:TeacherPassword"], teacher?.FullName ?? "Викладач",
            Domain.Roles.Teacher, teacher?.Id, logger);
    }

    private static async Task EnsureUser(UserManager<AppUser> users, string? email, string? password, string name,
        string role, int? teacherId, ILogger logger)
    {
        if (string.IsNullOrWhiteSpace(email)) return;
        if (await users.FindByEmailAsync(email) is not null) return;
        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Пароль для {Email} не задано (Seed:*Password), користувача не створено", email);
            return;
        }
        var user = new AppUser { UserName = email, Email = email, EmailConfirmed = true, DisplayName = name, TeacherId = teacherId };
        var res = await users.CreateAsync(user, password);
        if (!res.Succeeded)
        {
            logger.LogError("Не вдалося створити {Email}: {Errors}", email, string.Join("; ", res.Errors.Select(e => e.Description)));
            return;
        }
        await users.AddToRoleAsync(user, role);
    }
}

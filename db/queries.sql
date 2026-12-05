-- =====================================================================
-- Інформаційно-пошукові запити ІС «Музична школа» (SQL-версії звітів застосунку).
-- У застосунку ці ж запити написані через LINQ (EF Core) у Services/ReportService.cs,
-- а значення фільтрів передаються параметрами. Тут параметри задано змінними DECLARE.
-- =====================================================================
USE MusicSchoolIS;
GO

-- 1. Розклад викладача на тиждень (JOIN п'яти таблиць, фільтр за викладачем)
DECLARE @TeacherId INT = 1;
SELECT  l.DayOfWeek,
        l.StartTime,
        DATEADD(MINUTE, l.DurationMin, l.StartTime) AS EndTime,
        c.Number      AS Classroom,
        t.FullName    AS Teacher,
        s.FullName    AS Student,
        co.Name       AS Course
FROM Lessons l
JOIN Enrollments e ON e.Id = l.EnrollmentId
JOIN Students    s ON s.Id = e.StudentId
JOIN Courses     co ON co.Id = e.CourseId
JOIN Classrooms  c ON c.Id = l.ClassroomId
LEFT JOIN Teachers t ON t.Id = e.TeacherId
WHERE e.TeacherId = @TeacherId
ORDER BY l.DayOfWeek, l.StartTime;
GO

-- 2. Боржники за поточний місяць із сумою боргу (NOT EXISTS + GROUP BY)
DECLARE @Month DATE = DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1);
SELECT  s.FullName,
        s.ParentPhone,
        COUNT(*)            AS UnpaidPrograms,
        SUM(co.MonthlyFee)  AS Debt
FROM Enrollments e
JOIN Students s  ON s.Id = e.StudentId
JOIN Courses  co ON co.Id = e.CourseId
WHERE e.Status = N'навчається'
  AND e.StartDate <= EOMONTH(@Month)
  AND NOT EXISTS (SELECT 1 FROM Payments p WHERE p.EnrollmentId = e.Id AND p.PeriodMonth = @Month)
GROUP BY s.Id, s.FullName, s.ParentPhone
ORDER BY Debt DESC, s.FullName;
GO

-- 3. Кількість учнів за інструментами та категоріями (GROUP BY, COUNT DISTINCT)
DECLARE @Status NVARCHAR(15) = N'навчається';
SELECT  i.Category,
        i.Name                       AS Instrument,
        COUNT(DISTINCT e.StudentId)  AS Students,
        COUNT(*)                     AS Enrollments
FROM Enrollments e
JOIN Courses     co ON co.Id = e.CourseId
JOIN Instruments i  ON i.Id = co.InstrumentId
WHERE e.Status = @Status
GROUP BY i.Category, i.Name
ORDER BY i.Category, Students DESC;
GO

-- 4. Навантаження викладачів: заняття й години на тиждень, вартість години (LEFT JOIN + агрегати)
DECLARE @DepartmentId INT = NULL;   -- NULL = усі відділи
SELECT  t.FullName,
        d.Name                                   AS Department,
        COUNT(l.Id)                              AS LessonsPerWeek,
        CAST(ISNULL(SUM(l.DurationMin), 0) / 60.0 AS DECIMAL(5,1)) AS HoursPerWeek,
        t.Salary,
        CASE WHEN SUM(l.DurationMin) > 0
             THEN CAST(t.Salary / (SUM(l.DurationMin) / 60.0 * 4.33) AS DECIMAL(8,0)) END AS HourCost
FROM Teachers t
LEFT JOIN Departments d ON d.Id = t.DepartmentId
LEFT JOIN Enrollments e ON e.TeacherId = t.Id
LEFT JOIN Lessons     l ON l.EnrollmentId = e.Id
WHERE @DepartmentId IS NULL OR t.DepartmentId = @DepartmentId
GROUP BY t.Id, t.FullName, d.Name, t.Salary
ORDER BY HoursPerWeek DESC;
GO

-- 5. Фінансовий звіт за період: надходження за програмами й способами оплати (SUM, AVG)
DECLARE @From DATE = DATEADD(MONTH, -3, CAST(GETDATE() AS DATE)),
        @To   DATE = CAST(GETDATE() AS DATE);
SELECT  co.Name          AS Course,
        p.Method,
        COUNT(*)         AS PaymentsCount,
        SUM(p.Amount)    AS Total,
        CAST(AVG(p.Amount) AS DECIMAL(8,2)) AS Average
FROM Payments p
JOIN Enrollments e ON e.Id = p.EnrollmentId
JOIN Courses     co ON co.Id = e.CourseId
WHERE p.PaymentDate BETWEEN @From AND @To
GROUP BY co.Name, p.Method
ORDER BY Total DESC;
GO

-- 6. Успішність: середній бал на іспитах і конкурсах за викладачами й програмами (GROUP BY + HAVING).
-- Оцінка приєднується лише до того запису, за яким учень виступав (ep.EnrollmentId), тому вона
-- рахується рівно один раз, а не для кожної програми учня. Оцінки без запису виводить запит 6а.
DECLARE @MinCount INT = 2;
SELECT  t.FullName                         AS Teacher,
        co.Name                            AS Course,
        COUNT(*)                           AS Grades,
        CAST(AVG(CAST(ep.Grade AS DECIMAL(4,2))) AS DECIMAL(4,2)) AS AvgGrade,
        MIN(ep.Grade)                      AS MinGrade,
        MAX(ep.Grade)                      AS MaxGrade
FROM EventParticipants ep
JOIN Events      ev ON ev.Id = ep.EventId
JOIN Enrollments e  ON e.Id = ep.EnrollmentId AND e.StudentId = ep.StudentId
JOIN Teachers    t  ON t.Id = e.TeacherId
JOIN Courses     co ON co.Id = e.CourseId
WHERE ep.Grade IS NOT NULL
  AND ev.Type IN (N'іспит', N'конкурс')
GROUP BY t.Id, t.FullName, co.Id, co.Name
HAVING COUNT(*) >= @MinCount
ORDER BY AvgGrade DESC;
GO

-- 6а. Контроль: кожна виставлена оцінка має рівно одну програму або позначку «потребує звірки»
SELECT  COUNT(*)                                                            AS GradesTotal,
        SUM(CASE WHEN ep.EnrollmentId IS NOT NULL AND e.TeacherId IS NOT NULL THEN 1 ELSE 0 END) AS LinkedToProgram,
        SUM(CASE WHEN ep.EnrollmentId IS NULL OR e.TeacherId IS NULL THEN 1 ELSE 0 END)         AS NeedsReconcile
FROM EventParticipants ep
JOIN Events ev ON ev.Id = ep.EventId
LEFT JOIN Enrollments e ON e.Id = ep.EnrollmentId
WHERE ep.Grade IS NOT NULL
  AND ev.Type IN (N'іспит', N'конкурс');
GO

-- 7. Розширений пошук учнів за кількома критеріями одночасно (EXISTS, STRING_AGG)
DECLARE @Name NVARCHAR(100) = N'ко',      -- частина ПІБ
        @AgeFrom INT = 8, @AgeTo INT = 16,
        @InstrumentCategory NVARCHAR(20) = NULL,
        @CurMonth DATE = DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1);
SELECT  s.Id,
        s.FullName,
        DATEDIFF(YEAR, s.BirthDate, GETDATE())
          - CASE WHEN DATEADD(YEAR, DATEDIFF(YEAR, s.BirthDate, GETDATE()), s.BirthDate) > GETDATE() THEN 1 ELSE 0 END AS Age,
        s.ParentPhone,
        (SELECT STRING_AGG(co.Name, N', ') FROM Enrollments e JOIN Courses co ON co.Id = e.CourseId WHERE e.StudentId = s.Id) AS Programs,
        CASE WHEN EXISTS (SELECT 1 FROM Enrollments e
                          WHERE e.StudentId = s.Id AND e.Status = N'навчається'
                            AND NOT EXISTS (SELECT 1 FROM Payments p WHERE p.EnrollmentId = e.Id AND p.PeriodMonth = @CurMonth))
             THEN 1 ELSE 0 END AS HasDebt
FROM Students s
WHERE s.FullName LIKE N'%' + @Name + N'%'
  AND s.BirthDate <= DATEADD(YEAR, -@AgeFrom, CAST(GETDATE() AS DATE))
  AND s.BirthDate >  DATEADD(YEAR, -(@AgeTo + 1), CAST(GETDATE() AS DATE))
  AND (@InstrumentCategory IS NULL OR EXISTS (
        SELECT 1 FROM Enrollments e JOIN Courses co ON co.Id = e.CourseId JOIN Instruments i ON i.Id = co.InstrumentId
        WHERE e.StudentId = s.Id AND i.Category = @InstrumentCategory))
ORDER BY s.FullName;
GO

-- 8. Завантаженість аудиторій за днями тижня, % від робочого дня 08:00–20:00 (PIVOT)
SELECT  Classroom,
        ISNULL([1], 0) AS Mon, ISNULL([2], 0) AS Tue, ISNULL([3], 0) AS Wed,
        ISNULL([4], 0) AS Thu, ISNULL([5], 0) AS Fri, ISNULL([6], 0) AS Sat
FROM (
    SELECT c.Number AS Classroom, l.DayOfWeek,
           CAST(ROUND(100.0 * SUM(l.DurationMin) / 720, 0) AS INT) AS Pct
    FROM Classrooms c
    LEFT JOIN Lessons l ON l.ClassroomId = c.Id
    GROUP BY c.Number, l.DayOfWeek
) src
PIVOT (MAX(Pct) FOR DayOfWeek IN ([1], [2], [3], [4], [5], [6])) pvt
ORDER BY Classroom;
GO

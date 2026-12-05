DECLARE @__monthEnd_0 date = '2026-12-31';
DECLARE @__month_1 date = '2026-12-01';

SELECT [s].[FullName], [s].[ParentPhone], COUNT(*), (
    SELECT COALESCE(SUM([c0].[MonthlyFee]), 0.0)
    FROM [Enrollments] AS [e1]
    INNER JOIN [Students] AS [s1] ON [e1].[StudentId] = [s1].[Id]
    INNER JOIN [Courses] AS [c0] ON [e1].[CourseId] = [c0].[Id]
    WHERE [e1].[Status] = N'навчається' AND [e1].[StartDate] <= @__monthEnd_0 AND NOT EXISTS (
        SELECT 1
        FROM [Payments] AS [p1]
        WHERE [e1].[Id] = [p1].[EnrollmentId] AND [p1].[PeriodMonth] = @__month_1) AND [e].[StudentId] = [e1].[StudentId] AND [s].[FullName] = [s1].[FullName] AND [s].[ParentPhone] = [s1].[ParentPhone])
FROM [Enrollments] AS [e]
INNER JOIN [Students] AS [s] ON [e].[StudentId] = [s].[Id]
WHERE [e].[Status] = N'навчається' AND [e].[StartDate] <= @__monthEnd_0 AND NOT EXISTS (
    SELECT 1
    FROM [Payments] AS [p]
    WHERE [e].[Id] = [p].[EnrollmentId] AND [p].[PeriodMonth] = @__month_1)
GROUP BY [e].[StudentId], [s].[FullName], [s].[ParentPhone]
ORDER BY (
    SELECT COALESCE(SUM([c0].[MonthlyFee]), 0.0)
    FROM [Enrollments] AS [e1]
    INNER JOIN [Students] AS [s1] ON [e1].[StudentId] = [s1].[Id]
    INNER JOIN [Courses] AS [c0] ON [e1].[CourseId] = [c0].[Id]
    WHERE [e1].[Status] = N'навчається' AND [e1].[StartDate] <= @__monthEnd_0 AND NOT EXISTS (
        SELECT 1
        FROM [Payments] AS [p1]
        WHERE [e1].[Id] = [p1].[EnrollmentId] AND [p1].[PeriodMonth] = @__month_1) AND [e].[StudentId] = [e1].[StudentId] AND [s].[FullName] = [s1].[FullName] AND [s].[ParentPhone] = [s1].[ParentPhone]) DESC, [s].[FullName]
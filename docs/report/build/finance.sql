DECLARE @__from_0 date = '2026-07-01';
DECLARE @__to_1 date = '2026-12-05';

SELECT [c].[Name], [p].[Method], COUNT(*), COALESCE(SUM([p].[Amount]), 0.0), AVG([p].[Amount])
FROM [Payments] AS [p]
INNER JOIN [Enrollments] AS [e] ON [p].[EnrollmentId] = [e].[Id]
INNER JOIN [Courses] AS [c] ON [e].[CourseId] = [c].[Id]
WHERE [p].[PaymentDate] >= @__from_0 AND [p].[PaymentDate] <= @__to_1
GROUP BY [c].[Name], [p].[Method]
ORDER BY COALESCE(SUM([p].[Amount]), 0.0) DESC
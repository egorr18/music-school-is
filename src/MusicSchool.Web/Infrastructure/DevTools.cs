using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace MusicSchool.Web.Infrastructure;

/// <summary>
/// Службові команди для розробника (не потрібні для роботи сайту):
///   --run-sql &lt;файл&gt; [--server &lt;рядок підключення без БД&gt;]  виконує SQL-скрипт пакетами (розділювач GO);
///   --export-seed &lt;файл&gt;                                   зберігає поточні дані у вигляді INSERT-скрипта.
/// Використовуються, щоб перевірити, що db/schema.sql запускається на чистому сервері, і згенерувати db/seed.sql.
/// </summary>
public static class DevTools
{
    public static async Task<bool> TryRunAsync(string[] args, IConfiguration config)
    {
        var i = Array.IndexOf(args, "--run-sql");
        if (i >= 0)
        {
            var cs = ArgValue(args, "--server") ?? config.GetConnectionString("Default")!;
            await RunSqlAsync(args[i + 1], cs);
            return true;
        }
        i = Array.IndexOf(args, "--export-seed");
        if (i >= 0)
        {
            await ExportSeedAsync(args[i + 1], config.GetConnectionString("Default")!);
            return true;
        }
        return false;
    }

    private static string? ArgValue(string[] args, string name)
    {
        var i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    private static async Task RunSqlAsync(string file, string cs)
    {
        var batches = Regex.Split(await File.ReadAllTextAsync(file), @"^\s*GO\s*;?\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)
            .Where(b => !string.IsNullOrWhiteSpace(b)).ToList();
        await using var con = new SqlConnection(cs);
        con.InfoMessage += (_, e) => Console.WriteLine(e.Message);
        await con.OpenAsync();
        var n = 0;
        foreach (var b in batches)
        {
            await using var cmd = new SqlCommand(b, con) { CommandTimeout = 120 };
            await using var reader = await cmd.ExecuteReaderAsync();
            do
            {
                var rows = 0;
                if (reader.FieldCount > 0)
                    Console.WriteLine("  " + string.Join(" | ", Enumerable.Range(0, reader.FieldCount).Select(reader.GetName)));
                while (await reader.ReadAsync())
                {
                    if (rows < 8)
                        Console.WriteLine("  " + string.Join(" | ", Enumerable.Range(0, reader.FieldCount).Select(k => reader.GetValue(k))));
                    rows++;
                }
                if (reader.FieldCount > 0) Console.WriteLine($"  результат: {rows} рядків");
            } while (await reader.NextResultAsync());
            n++;
        }
        Console.WriteLine($"OK: виконано {n} пакетів з {file}");
    }

    // Порядок таблиць ураховує зовнішні ключі (спочатку батьківські)
    private static readonly string[] SeedTables =
    [
        "Departments", "Instruments", "Classrooms", "Teachers", "Courses", "Students", "Enrollments",
        "Lessons", "Payments", "Events", "EventParticipants"
    ];

    private static async Task ExportSeedAsync(string file, string cs)
    {
        await using var con = new SqlConnection(cs);
        await con.OpenAsync();
        var sb = new StringBuilder();
        sb.AppendLine("-- Тестове наповнення БД «Музична школа». Згенеровано з робочої БД командою --export-seed.");
        sb.AppendLine("-- Запускати після db/schema.sql. Облікові записи користувачів створює застосунок під час старту.");
        sb.AppendLine("USE MusicSchoolIS;");
        sb.AppendLine("GO");
        sb.AppendLine("SET NOCOUNT ON;");
        foreach (var t in SeedTables)
        {
            var cols = new List<string>();
            await using (var c = new SqlCommand(
                "SELECT name FROM sys.columns WHERE object_id = OBJECT_ID(@t) AND system_type_id <> 189 AND is_computed = 0 ORDER BY column_id", con))
            {
                c.Parameters.AddWithValue("@t", t);
                await using var r = await c.ExecuteReaderAsync();
                while (await r.ReadAsync()) cols.Add(r.GetString(0));
            }
            sb.AppendLine();
            sb.AppendLine($"-- {t}");
            sb.AppendLine($"SET IDENTITY_INSERT [{t}] ON;");
            var colList = string.Join(", ", cols.Select(c => $"[{c}]"));
            await using (var c = new SqlCommand($"SELECT {colList} FROM [{t}] ORDER BY [Id]", con))
            await using (var r = await c.ExecuteReaderAsync())
            {
                var rows = new List<string>();
                while (await r.ReadAsync())
                    rows.Add("(" + string.Join(", ", Enumerable.Range(0, r.FieldCount).Select(k => Literal(r.GetValue(k)))) + ")");
                foreach (var chunk in rows.Chunk(200))
                    sb.AppendLine($"INSERT INTO [{t}] ({colList}) VALUES\n  " + string.Join(",\n  ", chunk) + ";");
            }
            sb.AppendLine($"SET IDENTITY_INSERT [{t}] OFF;");
        }
        sb.AppendLine("GO");
        await File.WriteAllTextAsync(file, sb.ToString(), new UTF8Encoding(false));
        Console.WriteLine($"OK: {file}");
    }

    private static string Literal(object v) => v switch
    {
        DBNull => "NULL",
        string s => $"N'{s.Replace("'", "''")}'",
        bool b => b ? "1" : "0",
        DateTime d when d.TimeOfDay == TimeSpan.Zero => $"'{d:yyyy-MM-dd}'",
        DateTime d => $"'{d:yyyy-MM-ddTHH:mm:ss}'",
        TimeSpan t => $"'{t:hh\\:mm\\:ss}'",
        decimal m => m.ToString(CultureInfo.InvariantCulture),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => $"N'{v}'"
    };
}

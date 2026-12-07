using System.Globalization;
using Dapper;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Services;

public sealed class MeasurementStore(IDatabase database) : IMeasurementStore
{
    public IReadOnlyList<Measurement> List(DateOnly from, DateOnly to)
    {
        using var connection = database.Open();
        return connection
            .Query<(string Key, string Day, string Value)>(
                "SELECT key, measured_on, value FROM measurements WHERE measured_on BETWEEN @from AND @to ORDER BY measured_on;",
                new { from = Format(from), to = Format(to) })
            .Select(r => new Measurement(r.Key, Parse(r.Day), r.Value))
            .ToList();
    }

    public IReadOnlyList<(DateOnly Day, string Value)> History(string key)
    {
        using var connection = database.Open();
        return connection
            .Query<(string Day, string Value)>("SELECT measured_on, value FROM measurements WHERE key = @key ORDER BY measured_on;", new { key })
            .Select(r => (Parse(r.Day), r.Value))
            .ToList();
    }

    public void Save(string key, DateOnly day, string? value)
    {
        using var connection = database.Open();
        if (string.IsNullOrWhiteSpace(value))
        {
            connection.Execute("DELETE FROM measurements WHERE key = @key AND measured_on = @day;", new { key, day = Format(day) });
            return;
        }

        connection.Execute(
            """
            INSERT INTO measurements (key, measured_on, value) VALUES (@key, @day, @value)
            ON CONFLICT (key, measured_on) DO UPDATE SET value = excluded.value;
            """,
            new { key, day = Format(day), value = value.Trim() });
    }

    private static string Format(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static DateOnly Parse(string text) => DateOnly.ParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture);
}

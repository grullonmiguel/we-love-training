using System.Globalization;
using Dapper;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Services;

public sealed class BodyFatStore(IDatabase database) : IBodyFatStore
{
    public IReadOnlyList<BodyFatEntry> List()
    {
        using var connection = database.Open();
        return connection
            .Query<(string MeasuredOn, double Percent, string? Method)>(
                "SELECT measured_on, percent, method FROM body_fat ORDER BY measured_on;")
            .Select(r => new BodyFatEntry(DateOnly.ParseExact(r.MeasuredOn, "yyyy-MM-dd", CultureInfo.InvariantCulture), r.Percent, r.Method))
            .ToList();
    }

    public void Save(BodyFatEntry entry)
    {
        using var connection = database.Open();
        connection.Execute(
            """
            INSERT INTO body_fat (measured_on, percent, method) VALUES (@day, @percent, @method)
            ON CONFLICT (measured_on) DO UPDATE SET percent = excluded.percent, method = excluded.method;
            """,
            new { day = Format(entry.MeasuredOn), percent = entry.Percent, method = string.IsNullOrWhiteSpace(entry.Method) ? null : entry.Method.Trim() });
    }

    public void Delete(DateOnly measuredOn)
    {
        using var connection = database.Open();
        connection.Execute("DELETE FROM body_fat WHERE measured_on = @day;", new { day = Format(measuredOn) });
    }

    private static string Format(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}

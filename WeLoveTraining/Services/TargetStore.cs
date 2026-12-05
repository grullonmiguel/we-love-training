using System.Globalization;
using Dapper;
using WeLoveTraining.Helpers;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Services;

/// <summary>
/// Targets in training.db. Targets used to live in settings.json: the first read carries those over as in effect since the
/// beginning, then clears them from the settings file.
/// </summary>
public sealed class TargetStore(IDatabase database, ISettingsService settings) : ITargetStore
{
    private static readonly DateOnly Beginning = DateOnly.MinValue;
    private readonly Lock _carryOverLock = new();
    private bool _carriedOver;

    public IReadOnlyList<DatedTarget> History(string kind)
    {
        CarryOverFromSettings();
        using var connection = database.Open();
        return connection
            .Query<(string StartsOn, long? Value)>(
                "SELECT starts_on, value FROM targets WHERE kind = @kind ORDER BY starts_on;", new { kind })
            .Select(r => new DatedTarget(DateOnly.ParseExact(r.StartsOn, "yyyy-MM-dd", CultureInfo.InvariantCulture), (int?)r.Value))
            .ToList();
    }

    public void Set(string kind, int? value, DateOnly startsOn)
    {
        CarryOverFromSettings();
        using var connection = database.Open();
        connection.Execute(
            """
            INSERT INTO targets (kind, starts_on, value) VALUES (@kind, @startsOn, @value)
            ON CONFLICT (kind, starts_on) DO UPDATE SET value = excluded.value;
            """,
            new { kind, startsOn = startsOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), value });
    }

    // Once per run: a target still in settings.json is written to the database (if it has none for that kind) and removed from the file.
#pragma warning disable CS0618 // The legacy settings properties are read here and nowhere else.
    private void CarryOverFromSettings()
    {
        lock (_carryOverLock)
        {
            if (_carriedOver)
            {
                return;
            }

            _carriedOver = true;
            var current = settings.Current;
            if (current.CalorieTarget is null && current.ProteinTarget is null)
            {
                return;
            }

            using (var connection = database.Open())
            {
                foreach (var (kind, value) in new[] { (TargetKind.Calories, current.CalorieTarget), (TargetKind.Protein, current.ProteinTarget) })
                {
                    // NOT EXISTS keeps a target already in the database (an earlier carry-over that couldn't clear the file).
                    connection.Execute(
                        """
                        INSERT INTO targets (kind, starts_on, value)
                        SELECT @kind, @startsOn, @value
                        WHERE @value IS NOT NULL AND NOT EXISTS (SELECT 1 FROM targets WHERE kind = @kind);
                        """,
                        new { kind, startsOn = Beginning.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), value });
                }
            }

            current.CalorieTarget = null;
            current.ProteinTarget = null;
            settings.Save();
        }
    }
#pragma warning restore CS0618
}

using System.Globalization;
using System.Text.Json;
using Dapper;
using Microsoft.Data.Sqlite;
using WeLoveTraining.Helpers;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Services;

/// <summary>
/// Routine periods in training.db. The program start and week types used to live in settings.json: the first read carries
/// them over as a period named "Program", then clears them from the settings file.
/// </summary>
public sealed class RoutineStore(IDatabase database, ISettingsService settings) : IRoutineStore
{
    private readonly Lock _carryOverLock = new();
    private bool _carriedOver;

    public IReadOnlyList<RoutinePeriod> Periods()
    {
        CarryOverFromSettings();
        using var connection = database.Open();
        return RoutinePeriods.WithEnds(connection
            .Query<(long Id, string Name, string StartsOn, long Weeks)>("SELECT id, name, starts_on, weeks FROM routine_periods;")
            .Select(r => new RoutinePeriod(r.Id, r.Name, Day(r.StartsOn), (int)r.Weeks, DateOnly.MaxValue))
            .ToList());
    }

    public void Save(RoutinePeriod period)
    {
        CarryOverFromSettings();
        using var connection = database.Open();
        var values = new { period.Id, name = period.Name.Trim(), startsOn = Format(period.StartsOn), weeks = period.Weeks };
        try
        {
            connection.Execute(
                period.Id == 0
                    ? "INSERT INTO routine_periods (name, starts_on, week_types, weeks) VALUES (@name, @startsOn, '', @weeks);"
                    : "UPDATE routine_periods SET name = @name, starts_on = @startsOn, weeks = @weeks WHERE id = @Id;",
                values);
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19) // SQLITE_CONSTRAINT: starts_on is unique
        {
            throw new InvalidOperationException("Another period starts on that day. Choose a different first day.", ex);
        }
    }

    public IReadOnlyList<HevyRoutine> Routines(long periodId)
    {
        using var connection = database.Open();
        return connection
            .Query<string>("SELECT json FROM routine_snapshots WHERE period_id = @periodId ORDER BY position;", new { periodId })
            .Select(json => JsonSerializer.Deserialize<HevyRoutine>(json)!)
            .ToList();
    }

    public void SaveRoutines(long periodId, IReadOnlyList<HevyRoutine> routines)
    {
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        var places = connection
            .Query<(string Id, long Position)>("SELECT routine_id, position FROM routine_snapshots WHERE period_id = @periodId;", new { periodId }, transaction)
            .ToDictionary(r => r.Id, r => r.Position);
        var ordered = routines
            .Select((r, i) => (Routine: r, Place: places.TryGetValue(r.Id, out var place) ? place : long.MaxValue, Given: i))
            .OrderBy(r => r.Place).ThenBy(r => r.Given)
            .Select(r => r.Routine);
        connection.Execute("DELETE FROM routine_snapshots WHERE period_id = @periodId;", new { periodId }, transaction);
        connection.Execute(
            "INSERT INTO routine_snapshots (period_id, routine_id, position, json) VALUES (@periodId, @id, @position, @json);",
            ordered.Select((r, i) => new { periodId, id = r.Id, position = i, json = JsonSerializer.Serialize(r) }),
            transaction);
        transaction.Commit();
    }

    public void MoveRoutine(long periodId, string routineId, int offset)
    {
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        var ids = connection
            .Query<string>("SELECT routine_id FROM routine_snapshots WHERE period_id = @periodId ORDER BY position;", new { periodId }, transaction)
            .ToList();
        var from = ids.IndexOf(routineId);
        var to = from + offset;
        if (from < 0 || to < 0 || to >= ids.Count)
        {
            return;
        }

        (ids[from], ids[to]) = (ids[to], ids[from]);
        connection.Execute(
            "UPDATE routine_snapshots SET position = @position WHERE period_id = @periodId AND routine_id = @id;",
            ids.Select((id, i) => new { periodId, id, position = i }),
            transaction);
        transaction.Commit();
    }

    public string? LastRoutineId()
    {
        using var connection = database.Open();
        return connection.QueryFirstOrDefault<string?>(
            "SELECT routine_id FROM hevy_workouts WHERE routine_id IS NOT NULL ORDER BY start_time DESC LIMIT 1;");
    }

    public IReadOnlyDictionary<string, int> SessionsByRoutine(DateOnly from, DateOnly to)
    {
        using var connection = database.Open();
        return connection
            .Query<(string RoutineId, long Count)>(
                """
                SELECT coalesce(routine_id, ''), count(*) FROM hevy_workouts
                WHERE start_time >= @start AND start_time < @end
                GROUP BY coalesce(routine_id, '');
                """,
                new { start = HevyTrainingLog.UtcStartOf(from), end = HevyTrainingLog.UtcStartOf(to == DateOnly.MaxValue ? to : to.AddDays(1)) })
            .ToDictionary(r => r.RoutineId, r => (int)r.Count);
    }

    // Once per run: a program still in settings.json becomes the first period (if there is none yet) and is removed from the file.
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
            if (current.ProgramStart is not { } start)
            {
                return;
            }

            using (var connection = database.Open())
            {
                // NOT EXISTS keeps periods already there (an earlier carry-over that couldn't clear the file).
                connection.Execute(
                    """
                    INSERT INTO routine_periods (name, starts_on, week_types, weeks)
                    SELECT 'Program', @startsOn, '', @weeks WHERE NOT EXISTS (SELECT 1 FROM routine_periods);
                    """,
                    new { startsOn = Format(start), weeks = Weeks.SplitTypes(current.ProgramWeeks).Length });
            }

            current.ProgramStart = null;
            current.ProgramWeeks = null;
            settings.Save();
        }
    }
#pragma warning restore CS0618

    private static string Format(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static DateOnly Day(string text) => DateOnly.ParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture);
}

using System.Globalization;
using Dapper;
using Microsoft.Data.Sqlite;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Services;

public sealed class CheckInStore(IDatabase database) : ICheckInStore
{
    public CheckIn? Get(DateOnly weekStart)
    {
        using var connection = database.Open();
        var row = connection.QuerySingleOrDefault<(long Id, string? SubmittedAt)>(
            "SELECT id, submitted_at FROM check_ins WHERE week_start = @week;", new { week = Format(weekStart) });
        if (row == default)
        {
            return null;
        }

        var answers = connection
            .Query<(string Key, string? Value)>(
                "SELECT question_key, value FROM check_in_answers WHERE check_in_id = @id;", new { id = row.Id })
            .ToDictionary(a => a.Key, a => a.Value);

        var submittedAt = row.SubmittedAt is null
            ? (DateTime?)null
            : DateTime.Parse(row.SubmittedAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        return new CheckIn(weekStart, submittedAt, answers);
    }

    public void SaveAnswer(DateOnly weekStart, string questionKey, string? value)
    {
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        var id = EnsureCheckIn(connection, transaction, weekStart);
        connection.Execute(
            """
            INSERT INTO check_in_answers (check_in_id, question_key, value) VALUES (@id, @key, @value)
            ON CONFLICT (check_in_id, question_key) DO UPDATE SET value = excluded.value;
            """,
            new { id, key = questionKey, value = string.IsNullOrWhiteSpace(value) ? null : value.Trim() },
            transaction);
        transaction.Commit();
    }

    public void Submit(DateOnly weekStart)
    {
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        var id = EnsureCheckIn(connection, transaction, weekStart);
        connection.Execute("UPDATE check_ins SET submitted_at = @now WHERE id = @id;", new { id, now = Now() }, transaction);
        transaction.Commit();
    }

    // Creates the week's row on its first answer, and stamps updated_at on every change.
    private static long EnsureCheckIn(SqliteConnection connection, SqliteTransaction transaction, DateOnly weekStart) =>
        connection.ExecuteScalar<long>(
            """
            INSERT INTO check_ins (week_start, updated_at) VALUES (@week, @now)
            ON CONFLICT (week_start) DO UPDATE SET updated_at = excluded.updated_at
            RETURNING id;
            """,
            new { week = Format(weekStart), now = Now() },
            transaction);

    private static string Format(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string Now() => DateTime.Now.ToString("o", CultureInfo.InvariantCulture);
}

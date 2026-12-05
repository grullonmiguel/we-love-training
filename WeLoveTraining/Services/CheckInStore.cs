using System.Globalization;
using Dapper;
using Microsoft.Data.Sqlite;
using WeLoveTraining.Models;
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

        return new CheckIn(weekStart, ParseTime(row.SubmittedAt), answers);
    }

    public IReadOnlyList<CheckInSummary> List()
    {
        using var connection = database.Open();
        return connection
            .Query<(string Week, string? SubmittedAt, string? Weight)>(
                """
                SELECT c.week_start, c.submitted_at, a.value
                FROM check_ins c
                LEFT JOIN check_in_answers a ON a.check_in_id = c.id AND a.question_key = @key
                ORDER BY c.week_start DESC;
                """,
                new { key = CheckInQuestions.BodyWeightKey })
            .Select(r => new CheckInSummary(
                DateOnly.ParseExact(r.Week, "yyyy-MM-dd", CultureInfo.InvariantCulture), ParseTime(r.SubmittedAt), r.Weight))
            .ToList();
    }

    public IReadOnlyList<(DateOnly WeekStart, string Value)> AnswerHistory(string questionKey)
    {
        using var connection = database.Open();
        return connection
            .Query<(string Week, string Value)>(
                """
                SELECT c.week_start, a.value
                FROM check_ins c
                JOIN check_in_answers a ON a.check_in_id = c.id
                WHERE a.question_key = @key AND a.value IS NOT NULL
                ORDER BY c.week_start;
                """,
                new { key = questionKey })
            .Select(r => (DateOnly.ParseExact(r.Week, "yyyy-MM-dd", CultureInfo.InvariantCulture), r.Value))
            .ToList();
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

    private static DateTime? ParseTime(string? text) =>
        text is null ? null : DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

    private static string Format(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string Now() => DateTime.Now.ToString("o", CultureInfo.InvariantCulture);
}

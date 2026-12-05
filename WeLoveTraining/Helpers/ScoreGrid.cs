using System.Globalization;
using WeLoveTraining.Models;

namespace WeLoveTraining.Helpers;

/// <summary>One square of the grid: a week's 1 to 5 answer to one question, or null if it was left blank.</summary>
public sealed record ScoreCell(DateOnly Week, int? Score, string Description)
{
    public string Text => Score?.ToString(CultureInfo.CurrentCulture) ?? "–";

    /// <summary>How strongly the square is tinted: higher numbers are darker. It shows the number, not good or bad.</summary>
    public double Shade => Score is { } score ? 0.12 + (score - 1) * 0.22 : 0;

    /// <summary>On the two darkest tints the number is drawn in white.</summary>
    public bool IsDark => Score >= 4;
}

/// <summary>One question's row: its name, what 1 and 5 mean, and a square per week.</summary>
public sealed record ScoreRow(string Question, string Scale, IReadOnlyList<ScoreCell> Cells);

/// <summary>The "How you felt" grid on Home: weeks across, the 1 to 5 questions down, each square tinted by its number.</summary>
public static class ScoreGrid
{
    /// <summary>
    /// The last <paramref name="weeks"/> weeks that have any 1 to 5 answer, oldest first, and a row per 1 to 5 question in
    /// form order. <paramref name="historyByKey"/> holds each question's stored answers; values that are not 1 to 5 count as blank.
    /// </summary>
    public static (IReadOnlyList<DateOnly> Weeks, IReadOnlyList<ScoreRow> Rows) Build(
        IReadOnlyDictionary<string, IReadOnlyList<(DateOnly WeekStart, string Value)>> historyByKey, int weeks)
    {
        var questions = CheckInQuestions.All.Where(q => q.Kind == AnswerKind.Scale).ToList();
        var scores = questions.ToDictionary(
            q => q.Key,
            q => HomeSummary.RecentScores(historyByKey.GetValueOrDefault(q.Key) ?? [], int.MaxValue).ToDictionary(s => s.Week, s => s.Score));

        var shownWeeks = scores.Values.SelectMany(s => s.Keys).Distinct().Order().TakeLast(weeks).ToList();
        var rows = questions
            .Select(q => new ScoreRow(
                q.Text,
                $"1 {q.LowLabel} · 5 {q.HighLabel}",
                shownWeeks.Select(week =>
                {
                    var score = scores[q.Key].TryGetValue(week, out var s) ? s : (int?)null;
                    var answer = score is null ? "no answer" : $"{score} of 5";
                    return new ScoreCell(week, score, $"{q.Text}, week of {week.ToString("MMM d", CultureInfo.CurrentCulture)}: {answer}");
                }).ToList()))
            .ToList();
        return (shownWeeks, rows);
    }
}

using System.Globalization;
using WeLoveTraining.Models;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Helpers;

/// <summary>The words on the Home page's tiles, from the saved check-ins.</summary>
public static class HomeSummary
{
    /// <summary>"Not started yet", "12 of 21 answered" or "Submitted Dec 1".</summary>
    public static string CheckInStatus(CheckIn? thisWeek)
    {
        if (thisWeek?.SubmittedAt is { } at)
        {
            return $"Submitted {at.ToString("MMM d", CultureInfo.CurrentCulture)}";
        }

        var answered = CheckInQuestions.All.Count(q => !string.IsNullOrWhiteSpace(thisWeek?.Answers.GetValueOrDefault(q.Key)));
        return answered == 0 ? "Not started yet" : $"{answered} of {CheckInQuestions.All.Count} answered";
    }

    /// <summary>Under this week's session count: how far from her strength-day target, or how to get workouts in.</summary>
    public static string TrainingNote(int sessions, int target, bool isSample, DateTimeOffset? lastSync) => (isSample, lastSync) switch
    {
        (true, _) => "Sample workouts until Hevy is connected.",
        (false, null) => "Sync with Hevy on the Training page to see your workouts.",
        _ when sessions >= target => "Strength-day target reached this week.",
        _ => $"{target - sessions} more to reach your target of {target} this week.",
    };

    /// <summary>The latest weeks' 1 to 5 answers, oldest first; stored values that are not 1 to 5 are left out.</summary>
    public static IReadOnlyList<(DateOnly Week, int Score)> RecentScores(IEnumerable<(DateOnly WeekStart, string Value)> history, int weeks) =>
        history
            .Select(h => (h.WeekStart, Ok: int.TryParse(h.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var score), score))
            .Where(h => h.Ok && h.score is >= 1 and <= 5)
            .OrderBy(h => h.WeekStart)
            .TakeLast(weeks)
            .Select(h => (h.WeekStart, h.score))
            .ToList();
}

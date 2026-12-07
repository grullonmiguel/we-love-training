using System.Globalization;
using WeLoveTraining.Models;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Helpers;

/// <summary>The words on the Home page's tiles, from the saved check-ins.</summary>
public static class HomeSummary
{
    /// <summary>"Not started yet", "4 of 7 answered" or "Submitted Dec 1".</summary>
    public static string CheckInStatus(CheckIn? thisWeek)
    {
        if (thisWeek?.SubmittedAt is { } at)
        {
            return $"Submitted {at.ToString("MMM d", CultureInfo.CurrentCulture)}";
        }

        var answered = Answered(thisWeek);
        return answered == 0 ? "Not started yet" : $"{answered} of {CheckInQuestions.All.Count} answered";
    }

    /// <summary>0 to 100 for the check-in's progress bar; a submitted check-in is complete.</summary>
    public static int CheckInPercent(CheckIn? thisWeek) =>
        thisWeek?.SubmittedAt is not null ? 100 : Answered(thisWeek) * 100 / CheckInQuestions.All.Count;

    private static int Answered(CheckIn? thisWeek) =>
        CheckInQuestions.All.Count(q => !string.IsNullOrWhiteSpace(thisWeek?.Answers.GetValueOrDefault(q.Key)));

    /// <summary>Under this week's session count: how far from her strength-day target, or how to get workouts in.</summary>
    public static string TrainingNote(int sessions, int target, bool isSample, DateTimeOffset? lastSync) => (isSample, lastSync) switch
    {
        (true, _) => "Sample workouts until Hevy is connected.",
        (false, null) => "Sync with Hevy on the Training page to see your workouts.",
        _ when sessions >= target => "Strength-day target reached this week.",
        _ => $"{target - sessions} more to reach your target of {target} this week.",
    };
}

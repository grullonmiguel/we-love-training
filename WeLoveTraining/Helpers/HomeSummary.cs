namespace WeLoveTraining.Helpers;

/// <summary>The words on the Home page's tiles.</summary>
public static class HomeSummary
{
    /// <summary>Under this week's session count: when she last trained, or how to get workouts in.</summary>
    public static string TrainingNote(DateOnly? lastWorkout, DateOnly today, bool isSample, DateTimeOffset? lastSync) => (isSample, lastSync, lastWorkout) switch
    {
        (true, _, _) => "Sample workouts until Hevy is connected.",
        (false, null, _) => "Sync with Hevy on the Training page to see your workouts.",
        (_, _, null) => "No workouts in the last 8 weeks.",
        (_, _, { } day) => (today.DayNumber - day.DayNumber) switch
        {
            <= 0 => "Last workout today.",
            1 => "Last workout yesterday.",
            var days => $"Last workout {days} days ago.",
        },
    };
}

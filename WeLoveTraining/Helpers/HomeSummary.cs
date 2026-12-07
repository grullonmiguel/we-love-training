namespace WeLoveTraining.Helpers;

/// <summary>The words on the Home page's tiles.</summary>
public static class HomeSummary
{
    /// <summary>Under this week's session count: how far from her strength-day target, or how to get workouts in.</summary>
    public static string TrainingNote(int sessions, int target, bool isSample, DateTimeOffset? lastSync) => (isSample, lastSync) switch
    {
        (true, _) => "Sample workouts until Hevy is connected.",
        (false, null) => "Sync with Hevy on the Training page to see your workouts.",
        _ when sessions >= target => "Strength-day target reached this week.",
        _ => $"{target - sessions} more to reach your target of {target} this week.",
    };
}

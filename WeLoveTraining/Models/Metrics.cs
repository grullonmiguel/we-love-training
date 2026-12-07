namespace WeLoveTraining.Models;

/// <summary>What can be logged, in display order, grouped by <see cref="Metric.Group"/>.</summary>
public static class Metrics
{
    public const string BodyWeightKey = "body_weight";

    public const string WaistKey = "waist";

    public const string HipsKey = "hips";

    /// <summary>Counted in 8 oz glasses.</summary>
    public const string WaterKey = "water";

    /// <summary>Material Design icon name (PackIconKind) shown beside each group's title.</summary>
    public static IReadOnlyDictionary<string, string> GroupIcons { get; } = new Dictionary<string, string>
    {
        ["Body"] = "HumanFemale",
        ["Your day"] = "CalendarToday",
    };

    // Workouts and food come from Hevy and Cronometer; body fat is entered on its own on Home.
    // Keep a metric's key when its wording changes, so earlier values still line up.
    public static IReadOnlyList<Metric> All { get; } =
    [
        new(BodyWeightKey, "Body", "Body weight", WeeklyFigure.Average, "lbs", 60, 550),
        new(WaistKey, "Body", "Waist", WeeklyFigure.Average, "in", 15, 80),
        new(HipsKey, "Body", "Hips", WeeklyFigure.Average, "in", 20, 80),

        new(WaterKey, "Your day", "Water", WeeklyFigure.Average, "glasses", 0, 45),
        new("sleep_hours", "Your day", "Hours of sleep last night", WeeklyFigure.Average, "hours", 0, 24),
        new("other_workouts", "Your day", "Other workouts (F45, walks)", WeeklyFigure.Total, null, 0, 10),
        new("pain", "Your day", "Pain or injury", WeeklyFigure.Notes),
    ];
}

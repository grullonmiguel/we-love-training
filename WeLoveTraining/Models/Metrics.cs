namespace WeLoveTraining.Models;

/// <summary>What can be logged, in display order, grouped by <see cref="Metric.Group"/>.</summary>
public static class Metrics
{
    public const string BodyWeightKey = "body_weight";

    public const string WaistKey = "waist";

    public const string HipsKey = "hips";

    /// <summary>Optional tape measurements, each added from its own card on the Log page whenever she measures it.</summary>
    public const string MeasurementsGroup = "Measurements";

    /// <summary>Counted in 8 oz glasses.</summary>
    public const string WaterKey = "water";

    /// <summary>Material Design icon name (PackIconKind) shown beside each group's title.</summary>
    public static IReadOnlyDictionary<string, string> GroupIcons { get; } = new Dictionary<string, string>
    {
        ["Body"] = "HumanFemale",
        [MeasurementsGroup] = "TapeMeasure",
        ["Your day"] = "CalendarToday",
        ["Notes"] = "NoteTextOutline", // the Log page's notes (pain), shown apart at the bottom
    };

    // Workouts and food come from Hevy and Cronometer; body fat is entered on its own on Home.
    // Keep a metric's key when its wording changes, so earlier values still line up.
    public static IReadOnlyList<Metric> All { get; } =
    [
        new(BodyWeightKey, "Body", "Body weight", WeeklyFigure.Average, "lbs", 60, 550),
        new(WaistKey, "Body", "Waist", WeeklyFigure.Average, "in", 15, 80),

        new("neck", MeasurementsGroup, "Neck", WeeklyFigure.Average, "in", 8, 30),
        new(HipsKey, MeasurementsGroup, "Hips", WeeklyFigure.Average, "in", 20, 80),
        new("chest", MeasurementsGroup, "Chest", WeeklyFigure.Average, "in", 20, 80),
        new("upper_arm", MeasurementsGroup, "Upper arm", WeeklyFigure.Average, "in", 5, 30),
        new("thigh", MeasurementsGroup, "Thigh", WeeklyFigure.Average, "in", 10, 50),
        new("calves", MeasurementsGroup, "Calves", WeeklyFigure.Average, "in", 8, 30),

        new(WaterKey, "Your day", "Water", WeeklyFigure.Average, "glasses", 0, 45),
        new("sleep_hours", "Your day", "Hours of sleep last night", WeeklyFigure.Average, "hours", 0, 24),
        new("walking", "Your day", "Walking", WeeklyFigure.Average, "min", 0, 600),
        new("other_workouts", "Your day", "Other workouts (F45)", WeeklyFigure.Total, null, 0, 10),
        new("pain", "Your day", "Pain or injury", WeeklyFigure.Notes),
    ];
}

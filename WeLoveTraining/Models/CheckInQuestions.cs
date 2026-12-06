namespace WeLoveTraining.Models;

/// <summary>The weekly check-in form, in display order, grouped by <see cref="CheckInQuestion.Group"/>.</summary>
public static class CheckInQuestions
{
    /// <summary>The body weight question; the check-in history shows its answer for each week.</summary>
    public const string BodyWeightKey = "body_weight";

    // shortcut: the short list (2026-12-06) while the final set is decided: only numbers that chart against training and
    // diet, plus pain for safety. Workouts and food come from Hevy and Cronometer; body fat is entered on its own on Home.
    // Keep a question's key when its wording changes, so earlier answers still line up.
    /// <summary>Material Design icon name (PackIconKind) shown beside each group's title.</summary>
    public static IReadOnlyDictionary<string, string> GroupIcons { get; } = new Dictionary<string, string>
    {
        ["Body"] = "HumanFemale",
        ["Your week"] = "CalendarWeek",
    };

    public static IReadOnlyList<CheckInQuestion> All { get; } =
    [
        new(BodyWeightKey, "Body", "Body weight", AnswerKind.Number, "lbs", 60, 550),
        new("waist", "Body", "Waist", AnswerKind.Number, "in", 15, 80),
        new("hips", "Body", "Hips", AnswerKind.Number, "in", 20, 80),

        new("water", "Your week", "Water per day", AnswerKind.Number, "liters", 0, 10),
        new("sleep_hours", "Your week", "Average hours of sleep", AnswerKind.Number, null, 0, 24),
        new("other_workouts", "Your week", "Other workouts (F45, walks)", AnswerKind.Number, null, 0, 21),
        new("pain", "Your week", "Any pain or injury this week?", AnswerKind.Text, Optional: true),
    ];
}

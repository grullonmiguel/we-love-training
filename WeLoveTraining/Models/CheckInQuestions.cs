namespace WeLoveTraining.Models;

/// <summary>The weekly check-in form, in display order, grouped by <see cref="CheckInQuestion.Group"/>.</summary>
public static class CheckInQuestions
{
    /// <summary>The body weight question; the check-in history shows its answer for each week.</summary>
    public const string BodyWeightKey = "body_weight";

    // shortcut: placeholder questions; only body weight and energy are the coach's. Replace with the coach's real 21
    // when they arrive, keeping the keys of any question that stays so earlier answers still line up.
    /// <summary>Material Design icon name (PackIconKind) shown beside each group's title.</summary>
    public static IReadOnlyDictionary<string, string> GroupIcons { get; } = new Dictionary<string, string>
    {
        ["Body"] = "HumanFemale",
        ["How you felt"] = "HeartOutline",
        ["Training"] = "Dumbbell",
        ["Food"] = "FoodAppleOutline",
        ["Notes"] = "PencilOutline",
    };

    public static IReadOnlyList<CheckInQuestion> All { get; } =
    [
        new(BodyWeightKey, "Body", "Body weight", AnswerKind.Number, "lbs", 60, 550),
        new("waist", "Body", "Waist", AnswerKind.Number, "in", 15, 80, Optional: true),
        new("hips", "Body", "Hips", AnswerKind.Number, "in", 20, 80, Optional: true),

        new("energy", "How you felt", "Energy level", AnswerKind.Scale, LowLabel: "Very low", HighLabel: "Very high"),
        new("sleep_quality", "How you felt", "Sleep quality", AnswerKind.Scale, LowLabel: "Very poor", HighLabel: "Excellent"),
        new("sleep_hours", "How you felt", "Average hours of sleep", AnswerKind.Number, null, 0, 24),
        new("stress", "How you felt", "Stress level", AnswerKind.Scale, LowLabel: "Very low", HighLabel: "Very high"),
        new("mood", "How you felt", "Mood and motivation", AnswerKind.Scale, LowLabel: "Very low", HighLabel: "Very high"),
        new("soreness", "How you felt", "Muscle soreness", AnswerKind.Scale, LowLabel: "None", HighLabel: "Very sore"),
        new("hunger", "How you felt", "Hunger", AnswerKind.Scale, LowLabel: "Never hungry", HighLabel: "Always hungry"),
        new("digestion", "How you felt", "Digestion", AnswerKind.Scale, LowLabel: "Very poor", HighLabel: "Excellent"),

        new("strength_sessions", "Training", "Strength sessions completed", AnswerKind.Number, null, 0, 14),
        new("other_workouts", "Training", "Other workouts (F45, walks)", AnswerKind.Number, null, 0, 21),
        new("daily_steps", "Training", "Average daily steps", AnswerKind.Number, null, 0, 100_000, Optional: true),

        new("meal_plan", "Food", "Followed the meal plan", AnswerKind.Scale, LowLabel: "Not at all", HighLabel: "Fully"),
        new("meals_off_plan", "Food", "Meals off plan", AnswerKind.Number, null, 0, 35),
        new("water", "Food", "Water per day", AnswerKind.Number, "liters", 0, 10),

        new("pain", "Notes", "Any pain or injury this week?", AnswerKind.Text, Optional: true),
        new("win", "Notes", "Biggest win this week", AnswerKind.Text),
        new("challenge", "Notes", "Biggest challenge this week", AnswerKind.Text),
        new("coach_questions", "Notes", "Questions for the coach", AnswerKind.Text, Optional: true),
    ];
}

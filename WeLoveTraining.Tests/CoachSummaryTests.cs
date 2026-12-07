using WeLoveTraining.Helpers;
using WeLoveTraining.Models;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Tests;

public class CoachSummaryTests
{
    private static readonly DateOnly Week = new(2026, 11, 30);

    private static IReadOnlyList<WeightPoint> Weights(params double[] lbs) =>
        WeightTrend.Build(lbs.Select((w, i) => (Week.AddDays(7 * (i - lbs.Length + 1)), w.ToString(System.Globalization.CultureInfo.InvariantCulture))), DayOfWeek.Monday);

    [Fact]
    public void Build_includes_the_weight_trend()
    {
        // Six weeks ending this week: 150, 149, 149, 148, 147, 146.
        var text = CoachSummary.Build(Week, [], new AppSettings(), Weights(150, 149, 149, 148, 147, 146));

        Assert.Contains("- Latest week: 146 lbs (week of Nov 30)", text);
        Assert.Contains("- 4-week average: 147.5 lbs (4 weeks earlier 149.5 lbs, change -2)", text);
        Assert.Contains("- Change since the first week (Oct 26): -4 lbs", text);
    }

    [Fact]
    public void Build_ignores_later_weeks_and_skips_the_trend_without_weights()
    {
        var later = WeightTrend.Build([(Week.AddDays(7), "140")], DayOfWeek.Monday);

        Assert.DoesNotContain("Weight trend", CoachSummary.Build(Week, [], new AppSettings(), later));
    }

    [Fact]
    public void Build_turns_logged_days_into_weekly_figures()
    {
        Measurement[] entries =
        [
            new("water", Week.AddDays(-7), "6"),
            new("water", Week, "8"),
            new("water", Week.AddDays(2), "5"),
            new("other_workouts", Week.AddDays(1), "1"),
            new("other_workouts", Week.AddDays(3), "1"),
            new("pain", Week.AddDays(1), "Left knee"),
            new("waist", Week.AddDays(7), "30"), // next week: left out
        ];

        var text = CoachSummary.Build(Week, entries, new AppSettings(), []);

        Assert.Contains("- Water: 6.5 glasses (average of 2 days; last week 6 glasses, change +0.5)", text);
        Assert.Contains("- Other workouts (F45, walks): 2", text);
        Assert.Contains("- Pain or injury: Dec 1: Left knee", text);
        Assert.Contains("Not logged: Body weight, Waist, Hips, Hours of sleep last night", text);
    }

    [Fact]
    public void Build_includes_training_from_hevy_and_leaves_it_out_without()
    {
        // Week is Nov 30; the period started Nov 2 with 8 week types, so this is its week 5.
        var period = new WeLoveTraining.Services.Interfaces.RoutinePeriod(1, "Program 2", new DateOnly(2026, 11, 2), "Intro, Carga, Carga, CHOQUE, Descarga, Carga, CHOQUE, Descarga", new DateOnly(2026, 12, 27));
        Workout Session(int daysFromWeek, params WorkoutSet[] sets) => new(Week.AddDays(daysFromWeek), sets);
        var training = new CoachTraining(
            period,
            [
                Session(-14, new WorkoutSet("Hip thrust", "Glutes", 125, 10)),
                Session(-7, new WorkoutSet("Hip thrust", "Glutes", 130, 8)),
                Session(0, new WorkoutSet("Hip thrust", "Glutes", 135, 8), new WorkoutSet("Hip thrust", "Glutes", 135, 6), new WorkoutSet("Squat", "Legs", 95, 8)),
                Session(2, new WorkoutSet("Lat pulldown", "Back", 70, 10)),
            ],
            [new WeLoveTraining.Services.Interfaces.HevyRoutine("r1", "Lower A", null, DateTimeOffset.UnixEpoch,
                [new("Hip Thrust (Barbell)", "HT", null, 90, null, []), new("Squat (Barbell)", "SQ", null, 90, null, [])])]);

        var text = CoachSummary.Build(Week, [], new AppSettings(), [], training: training);

        Assert.Contains("- Routine period: Program 2, Nov 2 – Dec 27, 2026 (Week 5 of 8 · Descarga)", text);
        Assert.Contains("- Strength sessions this week: 2 (Mon Nov 30, Wed Dec 2)", text);
        Assert.Contains("- Hip thrust: top set 135 lbs × 8 (best earlier in this period: 130 lbs)", text);
        Assert.Contains("- Squat: top set 95 lbs × 8 (first time in this period)", text);
        Assert.Contains("- Lower A: Hip Thrust (Barbell), Squat (Barbell)", text);
        Assert.DoesNotContain("Training (logged in Hevy)", CoachSummary.Build(Week, [], new AppSettings(), []));
    }
}

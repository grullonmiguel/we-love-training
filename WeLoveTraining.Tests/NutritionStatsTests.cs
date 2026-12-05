using WeLoveTraining.Helpers;
using WeLoveTraining.Models;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Tests;

public class NutritionStatsTests
{
    [Fact]
    public void Adherence_counts_only_days_with_a_target()
    {
        (double, int?)[] days = [(1800, 1800), (1980, 1800), (1500, 1800), (2500, null)];

        // 1800 and 1980 are within 10% of 1800; 1500 isn't; the day without a target doesn't count.
        Assert.Equal("On target 2 of 3 days (67%)", NutritionStats.Adherence(days, NutritionStats.CaloriesOnTarget));
        Assert.Null(NutritionStats.Adherence([(1800, (int?)null)], NutritionStats.CaloriesOnTarget));
        Assert.True(NutritionStats.ProteinOnTarget(120, 120));
        Assert.False(NutritionStats.ProteinOnTarget(119, 120));
    }

    [Fact]
    public void Weekly_macros_average_the_logged_days()
    {
        DateOnly[] weeks = [new(2026, 11, 23), new(2026, 11, 30)];
        NutritionDay[] days =
        [
            new(new DateOnly(2026, 11, 23), 1800, 100, 200, 60),
            new(new DateOnly(2026, 11, 24), 1800, 120, 180, 50),
        ];

        var weekly = NutritionStats.Weekly(days, weeks, DayOfWeek.Monday);

        Assert.Equal(new WeeklyMacros(weeks[0], 110, 190, 55), weekly[0]);
        Assert.Equal(new WeeklyMacros(weeks[1], 0, 0, 0), weekly[1]);
    }

    [Fact]
    public void Body_fat_summary_gives_the_change_since_the_measurement_before()
    {
        BodyFatEntry[] entries = [new(new DateOnly(2026, 3, 2), 29.2, null), new(new DateOnly(2026, 10, 3), 28, "DEXA")];

        Assert.Null(BodyFat.Summary([]));
        Assert.Equal("Latest 29.2% on Mar 2, 2026", BodyFat.Summary(entries[..1]));
        Assert.Equal("Latest 28% on Oct 3, 2026 · down 1.2 points since Mar 2, 2026", BodyFat.Summary(entries));

        var text = CoachSummary.Build(new DateOnly(2026, 11, 30), null, null, new AppSettings(), [], 1800, null, entries);
        Assert.Contains("- Calories: 1800 kcal per day", text);
        Assert.Contains("- Protein: not set", text);
        Assert.Contains("- Body fat: 28% on Oct 3, 2026 (DEXA), change -1.2 points since Mar 2, 2026", text);
    }
}

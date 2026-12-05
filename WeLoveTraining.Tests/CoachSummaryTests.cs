using WeLoveTraining.Helpers;
using WeLoveTraining.Models;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Tests;

public class CoachSummaryTests
{
    private static readonly DateOnly Week = new(2026, 11, 30);

    private static IReadOnlyList<WeightPoint> Weights(params double[] lbs) =>
        WeightTrend.Build(lbs.Select((w, i) => new CheckInSummary(Week.AddDays(7 * (i - lbs.Length + 1)), null, w.ToString(System.Globalization.CultureInfo.InvariantCulture))));

    [Fact]
    public void Build_includes_the_weight_trend()
    {
        // Six weeks ending this week: 150, 149, 149, 148, 147, 146.
        var text = CoachSummary.Build(Week, null, null, new AppSettings(), Weights(150, 149, 149, 148, 147, 146));

        Assert.Contains("- Latest: 146 lbs (week of Nov 30)", text);
        Assert.Contains("- 4-week average: 147.5 lbs (4 weeks earlier 149.5 lbs, change -2)", text);
        Assert.Contains("- Change since the first weigh-in (Oct 26): -4 lbs", text);
    }

    [Fact]
    public void Build_ignores_later_weeks_and_skips_the_trend_without_weights()
    {
        var later = WeightTrend.Build([new CheckInSummary(Week.AddDays(7), null, "140")]);

        Assert.DoesNotContain("Weight trend", CoachSummary.Build(Week, null, null, new AppSettings(), later));
    }
}

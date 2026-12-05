using System.Globalization;
using WeLoveTraining.Helpers;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Tests;

public class WeightTrendTests
{
    private static CheckInSummary Week(string monday, string? lbs) =>
        new(DateOnly.Parse(monday, CultureInfo.InvariantCulture), null, lbs);

    [Fact]
    public void Build_sorts_oldest_first_and_skips_weeks_without_a_weight()
    {
        var points = WeightTrend.Build([Week("2026-11-16", "150"), Week("2026-11-09", null), Week("2026-11-02", "152")]);

        Assert.Equal([new DateOnly(2026, 11, 2), new DateOnly(2026, 11, 16)], points.Select(p => p.Week));
    }

    [Fact]
    public void Build_averages_only_the_week_and_the_three_before_it()
    {
        // Five weekly weights; the last average must leave out the first week (four weeks back).
        var points = WeightTrend.Build(
        [
            Week("2026-10-05", "160"), Week("2026-10-12", "150"), Week("2026-10-19", "150"),
            Week("2026-10-26", "150"), Week("2026-11-02", "150"),
        ]);

        Assert.Equal(160, points[0].Average);
        Assert.Equal(155, points[1].Average);
        Assert.Equal(150, points[4].Average);
    }

    [Fact]
    public void Build_counts_a_missed_week_as_a_gap_not_as_a_weigh_in()
    {
        // No weight on Oct 19: the Oct 26 average covers Oct 5 to Oct 26, so three weigh-ins.
        var points = WeightTrend.Build([Week("2026-10-05", "150"), Week("2026-10-12", "153"), Week("2026-10-26", "147")]);

        Assert.Equal(150, points[2].Average);
    }

    [Fact]
    public void Summary_reports_latest_average_and_change_since_first()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        var points = WeightTrend.Build([Week("2026-11-02", "145"), Week("2026-11-09", "142.5")]);

        Assert.Equal("Latest 142.5 lbs · 4-week average 143.8 lbs · down 2.5 lbs since Nov 2", WeightTrend.Summary(points));
        Assert.Null(WeightTrend.Summary([]));
    }
}

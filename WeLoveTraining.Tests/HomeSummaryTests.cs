using System.Globalization;
using WeLoveTraining.Helpers;

namespace WeLoveTraining.Tests;

public class HomeSummaryTests
{
    [Fact]
    public void ChangeSince_says_which_way_the_weight_moved()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        var before = new WeightPoint(new DateOnly(2026, 11, 16), 147.0, 147.0);

        Assert.Equal("down 0.9 lbs since Nov 16", WeightTrend.ChangeSince(before, before with { Lbs = 146.1 }));
        Assert.Equal("up 1.2 lbs since Nov 16", WeightTrend.ChangeSince(before, before with { Lbs = 148.2 }));
        Assert.Equal("no change since Nov 16", WeightTrend.ChangeSince(before, before));
    }

    [Fact]
    public void TrainingNote_says_when_she_last_trained()
    {
        var synced = DateTimeOffset.UnixEpoch;
        var today = new DateOnly(2026, 12, 6);
        Assert.Equal("Sample workouts until Hevy is connected.", HomeSummary.TrainingNote(today, today, isSample: true, lastSync: null));
        Assert.Equal("Sync with Hevy on the Training page to see your workouts.", HomeSummary.TrainingNote(null, today, isSample: false, lastSync: null));
        Assert.Equal("No workouts in the last 8 weeks.", HomeSummary.TrainingNote(null, today, isSample: false, synced));
        Assert.Equal("Last workout today.", HomeSummary.TrainingNote(today, today, isSample: false, synced));
        Assert.Equal("Last workout yesterday.", HomeSummary.TrainingNote(today.AddDays(-1), today, isSample: false, synced));
        Assert.Equal("Last workout 3 days ago.", HomeSummary.TrainingNote(today.AddDays(-3), today, isSample: false, synced));
    }
}

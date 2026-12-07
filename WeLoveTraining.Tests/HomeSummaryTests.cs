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
    public void TrainingNote_says_how_far_from_the_target()
    {
        var synced = DateTimeOffset.UnixEpoch;
        Assert.Equal("Sample workouts until Hevy is connected.", HomeSummary.TrainingNote(2, 3, isSample: true, lastSync: null));
        Assert.Equal("Sync with Hevy on the Training page to see your workouts.", HomeSummary.TrainingNote(0, 3, isSample: false, lastSync: null));
        Assert.Equal("1 more to reach your target of 3 this week.", HomeSummary.TrainingNote(2, 3, isSample: false, synced));
        Assert.Equal("Strength-day target reached this week.", HomeSummary.TrainingNote(4, 3, isSample: false, synced));
    }
}

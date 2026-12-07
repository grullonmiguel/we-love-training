using System.Globalization;
using WeLoveTraining.Helpers;
using WeLoveTraining.Models;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Tests;

public class HomeSummaryTests
{
    private static readonly DateOnly Monday = new(2026, 11, 30);

    [Fact]
    public void CheckInStatus_counts_only_answers_with_a_value()
    {
        // An empty answer row (a cleared field) is not an answer.
        var draft = new CheckIn(Monday, null, new Dictionary<string, string?> { ["waist"] = null, ["body_weight"] = "146", ["pain"] = "Left knee" });

        Assert.Equal($"2 of {CheckInQuestions.All.Count} answered", HomeSummary.CheckInStatus(draft));
        Assert.Equal("Not started yet", HomeSummary.CheckInStatus(null));
    }

    [Fact]
    public void CheckInPercent_is_the_share_answered_and_full_once_submitted()
    {
        var draft = new CheckIn(Monday, null, new Dictionary<string, string?> { ["body_weight"] = "146" });
        var submitted = draft with { SubmittedAt = new DateTime(2026, 12, 6) };

        Assert.Equal(0, HomeSummary.CheckInPercent(null));
        Assert.Equal(100 / CheckInQuestions.All.Count, HomeSummary.CheckInPercent(draft));
        Assert.Equal(100, HomeSummary.CheckInPercent(submitted));
    }

    [Fact]
    public void CheckInStatus_shows_the_submit_date_once_submitted()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        var submitted = new CheckIn(Monday, new DateTime(2026, 12, 6, 9, 30, 0), new Dictionary<string, string?>());

        Assert.Equal("Submitted Dec 6", HomeSummary.CheckInStatus(submitted));
    }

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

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
        var draft = new CheckIn(Monday, null, new Dictionary<string, string?> { ["energy"] = null, ["body_weight"] = "146", ["win"] = "Squats" });

        Assert.Equal($"2 of {CheckInQuestions.All.Count} answered", HomeSummary.CheckInStatus(draft));
        Assert.Equal("Not started yet", HomeSummary.CheckInStatus(null));
    }

    [Fact]
    public void CheckInStatus_shows_the_submit_date_once_submitted()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        var submitted = new CheckIn(Monday, new DateTime(2026, 12, 6, 9, 30, 0), new Dictionary<string, string?>());

        Assert.Equal("Submitted Dec 6", HomeSummary.CheckInStatus(submitted));
    }

    [Fact]
    public void RecentScores_keeps_the_latest_weeks_oldest_first_and_drops_bad_values()
    {
        var history = new[]
        {
            (new DateOnly(2026, 11, 23), "4"), (new DateOnly(2026, 11, 2), "2"), (new DateOnly(2026, 11, 9), "9"),
            (new DateOnly(2026, 11, 16), "3"), (new DateOnly(2026, 10, 26), "5"),
        };

        var scores = HomeSummary.RecentScores(history, 3);

        Assert.Equal([2, 3, 4], scores.Select(s => s.Score));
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

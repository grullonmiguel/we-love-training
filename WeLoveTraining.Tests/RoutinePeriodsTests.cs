using WeLoveTraining.Helpers;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Tests;

public class RoutinePeriodsTests
{
    private static readonly DateOnly Nov2 = new(2026, 11, 2);

    private static RoutinePeriod Period(long id, DateOnly start, int weeks) => new(id, $"P{id}", start, weeks, DateOnly.MaxValue);

    [Fact]
    public void A_period_lasts_its_weeks_or_until_the_next_one()
    {
        var periods = RoutinePeriods.WithEnds(
        [
            Period(2, Nov2.AddDays(21), 2), // starts a week before P1's 4 weeks are up
            Period(1, Nov2, 4),
            Period(3, Nov2.AddDays(70), 0),
        ]);

        Assert.Equal([1L, 2L, 3L], periods.Select(p => p.Id));
        Assert.Equal(Nov2.AddDays(20), periods[0].EndsOn);
        Assert.Equal(Nov2.AddDays(34), periods[1].EndsOn);
        Assert.Equal(DateOnly.MaxValue, periods[2].EndsOn);

        // Between P2's end and P3's start there is no current period; Shown falls back to the latest one started.
        Assert.Equal(1, RoutinePeriods.Current(periods, Nov2)!.Id);
        Assert.Null(RoutinePeriods.Current(periods, Nov2.AddDays(40)));
        Assert.Equal(2, RoutinePeriods.Shown(periods, Nov2.AddDays(40))!.Id);
        Assert.Equal(1, RoutinePeriods.Shown(periods, Nov2.AddDays(-5))!.Id); // nothing started yet: the next one
        Assert.Null(RoutinePeriods.Shown([], Nov2));
    }

    [Fact]
    public void Dates_read_as_words()
    {
        var period = RoutinePeriods.WithEnds([Period(1, Nov2, 8)])[0];
        var open = RoutinePeriods.WithEnds([Period(1, Nov2, 0)])[0];

        Assert.Equal("Nov 2 – Dec 27, 2026", RoutinePeriods.Dates(period));
        Assert.Equal("from Nov 2, 2026", RoutinePeriods.Dates(open));
    }

    [Fact]
    public void Sets_read_as_words_without_weights()
    {
        HevySet Set(string type, double? reps = null, double? from = null, double? to = null, double? seconds = null) =>
            new(type, 40, reps, null, seconds, from is null ? null : new HevyRepRange(from, to));
        HevyExercise Exercise(int? rest, params HevySet[] sets) => new("Squat", "SQ", null, rest, null, sets);

        Assert.Equal("3 × 8–12 reps · 1 warm-up · rest 1:30",
            RoutinePeriods.Sets(Exercise(90, Set("warmup", 10), Set("normal", from: 8, to: 12), Set("normal", from: 8, to: 12), Set("failure", from: 8, to: 12))));
        Assert.Equal("10 reps, 8 reps, 6 reps", RoutinePeriods.Sets(Exercise(null, Set("normal", 10), Set("normal", 8), Set("dropset", 6))));
        Assert.Equal("2 × 30 s", RoutinePeriods.Sets(Exercise(0, Set("normal", seconds: 30), Set("normal", seconds: 30))));
        Assert.Equal("1 × 10 reps", RoutinePeriods.Sets(Exercise(null, Set("normal", from: 10, to: 10))));
    }

    [Fact]
    public void Next_follows_her_order_and_wraps_around()
    {
        string[] order = ["pushA", "pullA", "legsA"];

        Assert.Equal("pushA", RoutinePeriods.Next(order, null)); // nothing done yet
        Assert.Equal("pushA", RoutinePeriods.Next(order, "other")); // last workout from a routine not in this period
        Assert.Equal("pullA", RoutinePeriods.Next(order, "pushA"));
        Assert.Equal("pushA", RoutinePeriods.Next(order, "legsA"));
        Assert.Null(RoutinePeriods.Next([], "pushA"));
    }
}

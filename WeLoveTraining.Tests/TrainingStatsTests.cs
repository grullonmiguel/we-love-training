using WeLoveTraining.Helpers;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Tests;

public class TrainingStatsTests
{
    // Two Monday-start weeks: Nov 23 and Nov 30, 2026.
    private static readonly DateOnly[] Weeks2 = [new(2026, 11, 23), new(2026, 11, 30)];

    private static Workout Session(int month, int day, params (string Exercise, string Group, double Lbs, int Reps)[] sets) =>
        new(new DateOnly(2026, month, day), sets.Select(s => new WorkoutSet(s.Exercise, s.Group, s.Lbs, s.Reps)).ToList());

    private static readonly IReadOnlyList<Workout> Workouts =
    [
        Session(11, 23, ("Squat", "Legs", 95, 10), ("Squat", "Legs", 100, 8)),
        Session(11, 25, ("Lat pulldown", "Back", 70, 10)),
        Session(12, 2, ("Squat", "Legs", 105, 8)),
    ];

    [Fact]
    public void Sessions_are_counted_per_week_and_this_week_is_left_out_of_the_target_count()
    {
        var sessions = TrainingStats.SessionsPerWeek(Workouts, Weeks2, DayOfWeek.Monday);

        Assert.Equal([2, 1], sessions);
        Assert.Equal("This week 1 of 2 sessions · target met 1 of the last 1 weeks", TrainingStats.SessionsSummary(sessions, 2));
    }

    [Fact]
    public void Top_weights_and_gains_use_the_heaviest_set_each_week()
    {
        Assert.Equal([(Weeks2[0], 100d), (Weeks2[1], 105d)], TrainingStats.TopWeights(Workouts, "Squat", DayOfWeek.Monday));

        // Lat pulldown was done in one week only, so it has no gain yet.
        var gain = Assert.Single(TrainingStats.Gains(Workouts, DayOfWeek.Monday));
        Assert.Equal("Squat", gain.Exercise);
        Assert.Equal(5, gain.Percent, 3);
    }

    [Fact]
    public void Volume_is_weight_times_reps_per_muscle_group_per_week()
    {
        var volume = TrainingStats.VolumeByWeek(Workouts, Weeks2, DayOfWeek.Monday);

        Assert.Equal([1750d, 840d], volume["Legs"]);
        Assert.Equal([700d, 0d], volume["Back"]);
    }

    [Fact]
    public void Calendar_marks_trained_and_future_days()
    {
        var calendar = TrainingStats.Calendar(Workouts, Weeks2, today: new DateOnly(2026, 12, 2));

        Assert.Equal(2, calendar.Count);
        Assert.True(calendar[0].Days[0].Trained);
        Assert.False(calendar[0].Days[1].Trained);
        Assert.True(calendar[1].Days[2].Trained);
        Assert.False(calendar[1].Days[2].IsFuture);
        Assert.True(calendar[1].Days[3].IsFuture);
    }

    [Fact]
    public void Last_weeks_end_with_this_week_and_program_schedule_follows_the_types()
    {
        Assert.Equal(Weeks2, Weeks.Last(2, new DateOnly(2026, 12, 2), DayOfWeek.Monday));
        Assert.Equal(
            [(new DateOnly(2026, 11, 2), "Carga"), (new DateOnly(2026, 11, 9), "CHOQUE")],
            Weeks.ProgramSchedule(new DateOnly(2026, 11, 2), "Carga, CHOQUE"));
        Assert.Empty(Weeks.ProgramSchedule(null, "Carga"));
    }
}

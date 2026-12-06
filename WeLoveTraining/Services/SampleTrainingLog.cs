using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Services;

/// <summary>
/// Made-up workouts so the Training page can be laid out before Hevy sync exists: Monday, Wednesday and Friday, lower and
/// upper body in turn, weights creeping up week by week to this week, and now and then a missed session. Seeded by the day,
/// so the page doesn't change between visits. Register it instead of HevyTrainingLog to see the layout without Hevy Pro.
/// </summary>
public sealed class SampleTrainingLog : ITrainingLog
{
    private static readonly (string Name, string Group, double StartLbs)[] Lower =
    [
        ("Squat", "Legs", 95), ("Romanian deadlift", "Legs", 85), ("Hip thrust", "Glutes", 135), ("Leg press", "Legs", 180),
    ];

    private static readonly (string Name, string Group, double StartLbs)[] Upper =
    [
        ("Lat pulldown", "Back", 70), ("Seated row", "Back", 60), ("Shoulder press", "Shoulders", 25), ("Chest press", "Chest", 40),
    ];

    public bool IsSample => true;

    public IReadOnlyList<Workout> Workouts(DateOnly from, DateOnly to)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var workouts = new List<Workout>();
        for (var day = from; day <= to && day <= today; day = day.AddDays(1))
        {
            if (day.DayOfWeek is not (DayOfWeek.Monday or DayOfWeek.Wednesday or DayOfWeek.Friday))
            {
                continue;
            }

            var random = new Random(day.DayNumber);
            if (random.NextDouble() < 0.15)
            {
                continue; // a missed session
            }

            // Lower and upper body take turns; the weights rise about 2.5% a week, reaching the starting weights this week.
            var exercises = day.DayNumber / 2 % 2 == 0 ? Lower : Upper;
            var weeksAgo = (today.DayNumber - day.DayNumber) / 7;
            var sets = new List<WorkoutSet>();
            foreach (var (name, group, start) in exercises)
            {
                var lbs = Math.Round(start * Math.Max(0.5, 1 - 0.025 * weeksAgo) / 2.5) * 2.5;
                for (var set = 0; set < 3; set++)
                {
                    sets.Add(new WorkoutSet(name, group, lbs, random.Next(8, 13)));
                }
            }

            workouts.Add(new Workout(day, sets));
        }

        return workouts;
    }
}

using System.Globalization;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Helpers;

/// <summary>An exercise's top weight in its first and latest week, and the gain between them (the sheet's "Mejora S1 → S7").</summary>
public sealed record ExerciseGain(string Exercise, DateOnly FirstWeek, double FirstLbs, DateOnly LatestWeek, double LatestLbs)
{
    public double Percent => FirstLbs == 0 ? 0 : (LatestLbs - FirstLbs) / FirstLbs * 100;

    public string FirstText => WeightTrend.Lbs(FirstLbs);

    public string LatestText => WeightTrend.Lbs(LatestLbs);

    public string PercentText => Percent.ToString("+0.#'%';-0.#'%';0'%'", CultureInfo.CurrentCulture);
}

/// <summary>One day in the consistency calendar.</summary>
public sealed record CalendarDay(DateOnly Date, bool Trained, bool IsFuture)
{
    public string Description => $"{Date.ToString("dddd, MMM d", CultureInfo.CurrentCulture)}: {(IsFuture ? "not yet" : Trained ? "trained" : "rest")}";
}

/// <summary>One week of the consistency calendar: its label and a day per column.</summary>
public sealed record CalendarWeek(string Label, IReadOnlyList<CalendarDay> Days);

/// <summary>The Training page's numbers, from logged workouts. Weeks start on the day set in Profile.</summary>
public static class TrainingStats
{
    /// <summary>Sessions in each of <paramref name="weeks"/> (week starts, oldest first).</summary>
    public static IReadOnlyList<int> SessionsPerWeek(IReadOnlyList<Workout> workouts, IReadOnlyList<DateOnly> weeks, DayOfWeek firstDay) =>
        weeks.Select(week => workouts.Count(w => Weeks.StartOf(w.Date, firstDay) == week)).ToList();

    /// <summary>"This week 2 sessions · 3.5 a week on average over the last 7 weeks", also the chart's screen-reader text.</summary>
    public static string SessionsSummary(IReadOnlyList<int> sessions)
    {
        if (sessions.Count == 0)
        {
            return "No weeks to show.";
        }

        // This week isn't over, so the average covers the finished weeks only.
        var finished = sessions.Take(sessions.Count - 1).ToList();
        var text = $"This week {sessions[^1]} {(sessions[^1] == 1 ? "session" : "sessions")}";
        return finished.Count == 0
            ? text
            : $"{text} · {finished.Average():0.#} a week on average over the last {finished.Count} weeks";
    }

    /// <summary>Every exercise logged, A to Z.</summary>
    public static IReadOnlyList<string> Exercises(IReadOnlyList<Workout> workouts) =>
        workouts.SelectMany(w => w.Sets).Select(s => s.Exercise).Distinct().Order(StringComparer.CurrentCulture).ToList();

    /// <summary>The heaviest set of <paramref name="exercise"/> in each week it was done, oldest first.</summary>
    public static IReadOnlyList<(DateOnly Week, double Lbs)> TopWeights(IReadOnlyList<Workout> workouts, string exercise, DayOfWeek firstDay) =>
        workouts
            .SelectMany(w => w.Sets.Where(s => s.Exercise == exercise).Select(s => (Week: Weeks.StartOf(w.Date, firstDay), s.Lbs)))
            .GroupBy(s => s.Week)
            .OrderBy(g => g.Key)
            .Select(g => (g.Key, g.Max(s => s.Lbs)))
            .ToList();

    /// <summary>For each exercise done in at least two weeks: the top weight in its first and latest week.</summary>
    public static IReadOnlyList<ExerciseGain> Gains(IReadOnlyList<Workout> workouts, DayOfWeek firstDay) =>
        Exercises(workouts)
            .Select(exercise => (exercise, tops: TopWeights(workouts, exercise, firstDay)))
            .Where(e => e.tops.Count > 1)
            .Select(e => new ExerciseGain(e.exercise, e.tops[0].Week, e.tops[0].Lbs, e.tops[^1].Week, e.tops[^1].Lbs))
            .ToList();

    /// <summary>Weight × reps per muscle group in each of <paramref name="weeks"/>: a value per week, in the weeks' order.</summary>
    public static IReadOnlyDictionary<string, double[]> VolumeByWeek(IReadOnlyList<Workout> workouts, IReadOnlyList<DateOnly> weeks, DayOfWeek firstDay)
    {
        var volume = new SortedDictionary<string, double[]>(StringComparer.CurrentCulture);
        foreach (var workout in workouts)
        {
            var index = IndexOf(weeks, Weeks.StartOf(workout.Date, firstDay));
            if (index < 0)
            {
                continue;
            }

            foreach (var set in workout.Sets)
            {
                if (!volume.TryGetValue(set.MuscleGroup, out var perWeek))
                {
                    volume[set.MuscleGroup] = perWeek = new double[weeks.Count];
                }

                perWeek[index] += set.Lbs * set.Reps;
            }
        }

        return volume;
    }

    /// <summary>A row per week (oldest first), a column per day of the week, marked where she trained.</summary>
    public static IReadOnlyList<CalendarWeek> Calendar(IReadOnlyList<Workout> workouts, IReadOnlyList<DateOnly> weeks, DateOnly today)
    {
        var trained = workouts.Select(w => w.Date).ToHashSet();
        return weeks
            .Select(week => new CalendarWeek(
                week.ToString("MMM d", CultureInfo.CurrentCulture),
                Enumerable.Range(0, 7).Select(i => week.AddDays(i)).Select(day => new CalendarDay(day, trained.Contains(day), day > today)).ToList()))
            .ToList();
    }

    private static int IndexOf(IReadOnlyList<DateOnly> weeks, DateOnly week)
    {
        for (var i = 0; i < weeks.Count; i++)
        {
            if (weeks[i] == week)
            {
                return i;
            }
        }

        return -1;
    }
}

using System.Globalization;
using System.Text;
using WeLoveTraining.Models;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Helpers;

/// <summary>
/// Her training for the summary, from Hevy: the routine period (null if none), its workouts up to the end of the week (or the
/// last 8 weeks without a period), and the routines she follows in it.
/// </summary>
public sealed record CoachTraining(RoutinePeriod? Period, IReadOnlyList<Workout> Workouts, IReadOnlyList<HevyRoutine> Routines);

/// <summary>
/// The weekly summary she pastes into her AI coach: the coaching rules, her targets and safety notes, then the week's
/// log, with last week's figure beside each number. Plain text with no name or other identifying details.
/// Numbers use the invariant culture (a dot for decimals), the same as they are stored.
/// </summary>
public static class CoachSummary
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    /// <param name="entries">What she logged, at least this week and the one before.</param>
    /// <param name="weights">Every week's average body weight with its 4-week average (<see cref="WeightTrend.Build"/>); weeks after <paramref name="weekStart"/> are ignored.</param>
    /// <param name="calorieTarget">The calorie target in effect that week; <paramref name="proteinTarget"/> the same for protein.</param>
    /// <param name="bodyFat">Every body fat measurement, oldest first; the latest one up to the end of the week is included.</param>
    /// <param name="training">Her workouts and routines from Hevy; null leaves the training section out (not synced, or sample data).</param>
    public static string Build(
        DateOnly weekStart,
        IReadOnlyList<Measurement> entries,
        AppSettings settings,
        IReadOnlyList<WeightPoint> weights,
        int? calorieTarget = null,
        int? proteinTarget = null,
        IReadOnlyList<BodyFatEntry>? bodyFat = null,
        CoachTraining? training = null)
    {
        var text = new StringBuilder();
        text.AppendLine(Invariant, $"My log for the week of {weekStart:MMMM d, yyyy}");
        text.AppendLine();
        text.AppendLine("You are my personal trainer and nutrition coach. Read my week below and reply with how the week went, "
            + "what went well, what to focus on next week, and any questions you have for me. Never prescribe weights; I choose "
            + "those myself. A day with nothing logged is unknown, not zero. Follow my safety notes. This is not medical advice.");

        text.AppendLine();
        text.AppendLine("Targets");
        text.AppendLine(Invariant, $"- Calories: {(calorieTarget is { } kcal ? $"{kcal} kcal per day" : "not set")}");
        text.AppendLine(Invariant, $"- Protein: {(proteinTarget is { } grams ? $"{grams} g per day" : "not set")}");

        text.AppendLine();
        text.AppendLine("Safety notes");
        text.AppendLine(string.IsNullOrWhiteSpace(settings.SafetyNotes) ? "None." : settings.SafetyNotes.Trim());

        AppendWeightTrend(text, weights.Where(w => w.Week <= weekStart).ToList());
        AppendBodyFat(text, bodyFat?.Where(b => b.MeasuredOn < weekStart.AddDays(7)).ToList() ?? []);
        if (training is not null)
        {
            AppendTraining(text, training, weekStart);
        }

        AppendLog(text, weekStart, entries);

        return text.ToString().TrimEnd();
    }

    // The trend, not just last week: one heavy or light week means little next to the 4-week average.
    private static void AppendWeightTrend(StringBuilder text, IReadOnlyList<WeightPoint> weights)
    {
        if (weights.Count == 0)
        {
            return;
        }

        var latest = weights[^1];
        text.AppendLine();
        text.AppendLine("Weight trend (weekly average of weigh-ins)");
        text.AppendLine(Invariant, $"- Latest week: {latest.Lbs:0.#} lbs (week of {latest.Week:MMM d})");

        var average = $"- 4-week average: {latest.Average.ToString("0.#", Invariant)} lbs";
        var monthAgo = weights.LastOrDefault(w => w.Week <= latest.Week.AddDays(-28));
        text.AppendLine(monthAgo is null
            ? average
            : $"{average} (4 weeks earlier {monthAgo.Average.ToString("0.#", Invariant)} lbs, change {Change(latest.Average - monthAgo.Average)})");

        if (weights.Count > 1)
        {
            text.AppendLine(Invariant, $"- Change since the first week ({weights[0].Week:MMM d}): {Change(latest.Lbs - weights[0].Lbs)} lbs");
        }
    }

    // Logged in Hevy: the week's sessions, each exercise's top set against the best earlier in the period, and the routines.
    // Weights are what she lifted; the instructions above tell the coach never to prescribe them.
    private static void AppendTraining(StringBuilder text, CoachTraining training, DateOnly weekStart)
    {
        var weekEnd = weekStart.AddDays(6);
        var thisWeek = training.Workouts.Where(w => w.Date >= weekStart && w.Date <= weekEnd).ToList();
        var earlier = training.Workouts.Where(w => w.Date < weekStart).ToList();

        text.AppendLine();
        text.AppendLine("Training (logged in Hevy)");
        if (training.Period is { } period)
        {
            var status = Weeks.ProgramStatus(period.StartsOn, period.Weeks, weekStart);
            text.AppendLine(Invariant, $"- Routine period: {period.Name}, {RoutinePeriods.Dates(period)}{(status is null ? string.Empty : $" ({status})")}");
        }

        text.AppendLine(Invariant, $"- Strength sessions this week: {thisWeek.Count}{(thisWeek.Count == 0 ? string.Empty : $" ({string.Join(", ", thisWeek.Select(w => w.Date.ToString("ddd MMM d", Invariant)))})")}");

        var (bestLabel, firstLabel) = training.Period is null
            ? ("best in the weeks before", "first time in the last 8 weeks")
            : ("best earlier in this period", "first time in this period");
        foreach (var exercise in thisWeek.SelectMany(w => w.Sets).GroupBy(s => s.Exercise))
        {
            var top = exercise.OrderByDescending(s => s.Lbs).ThenByDescending(s => s.Reps).First();
            var best = earlier.SelectMany(w => w.Sets).Where(s => s.Exercise == exercise.Key).Select(s => (double?)s.Lbs).Max();
            var against = best is { } lbs ? string.Create(Invariant, $"{bestLabel}: {lbs:0.#} lbs") : firstLabel;
            text.AppendLine(Invariant, $"- {exercise.Key}: top set {top.Lbs:0.#} lbs × {top.Reps} ({against})");
        }

        if (training.Routines.Count > 0)
        {
            text.AppendLine();
            text.AppendLine("Current routines");
            foreach (var routine in training.Routines)
            {
                text.AppendLine($"- {routine.Title}: {string.Join(", ", routine.Exercises.Select(e => e.Title))}");
            }
        }
    }

    // Measured now and then, not weekly: the latest one with its date, and the change since the one before.
    private static void AppendBodyFat(StringBuilder text, IReadOnlyList<BodyFatEntry> measurements)
    {
        if (measurements.Count == 0)
        {
            return;
        }

        var latest = measurements[^1];
        var line = $"- Body fat: {latest.Percent.ToString("0.#", Invariant)}% on {latest.MeasuredOn.ToString("MMM d, yyyy", Invariant)}";
        if (!string.IsNullOrWhiteSpace(latest.Method))
        {
            line += $" ({latest.Method.Trim()})";
        }

        if (measurements.Count > 1)
        {
            var before = measurements[^2];
            line += $", change {Change(latest.Percent - before.Percent)} points since {before.MeasuredOn.ToString("MMM d, yyyy", Invariant)}";
        }

        text.AppendLine();
        text.AppendLine("Body fat (measured now and then, not weekly)");
        text.AppendLine(line);
    }

    private static string Change(double change) => change.ToString("+0.#;-0.#;0", Invariant);

    // Each metric's week as one figure beside last week's. Unlogged days are left out, never counted as zero.
    private static void AppendLog(StringBuilder text, DateOnly weekStart, IReadOnlyList<Measurement> entries)
    {
        var unlogged = new List<string>();
        foreach (var group in Metrics.All.GroupBy(m => m.Group))
        {
            var lines = new List<string>();
            foreach (var metric in group)
            {
                var line = metric.Weekly == WeeklyFigure.Notes ? Notes(metric, weekStart, entries) : Figure(metric, weekStart, entries);
                if (line is null)
                {
                    // Optional measurements are taken now and then, so a week without one isn't worth mentioning.
                    if (metric.Group != Metrics.MeasurementsGroup)
                    {
                        unlogged.Add(metric.Text);
                    }

                    continue;
                }

                lines.Add($"- {metric.Text}: {line}");
            }

            // A group with nothing logged gets no heading; its metrics are listed under "Not logged".
            if (lines.Count > 0)
            {
                text.AppendLine();
                text.AppendLine(group.Key);
                lines.ForEach(line => text.AppendLine(line));
            }
        }

        if (unlogged.Count > 0)
        {
            text.AppendLine();
            text.AppendLine($"Not logged: {string.Join(", ", unlogged)}");
        }
    }

    private static IEnumerable<Measurement> InWeek(Metric metric, DateOnly weekStart, IReadOnlyList<Measurement> entries) =>
        entries.Where(e => e.Key == metric.Key && e.Day >= weekStart && e.Day < weekStart.AddDays(7)).OrderBy(e => e.Day);

    // One line per week keeps the list readable for the AI.
    private static string? Notes(Metric metric, DateOnly weekStart, IReadOnlyList<Measurement> entries)
    {
        var notes = InWeek(metric, weekStart, entries)
            .Select(e => string.Create(Invariant, $"{e.Day:MMM d}: {e.Value.Trim().ReplaceLineEndings(" ")}"))
            .ToList();
        return notes.Count == 0 ? null : string.Join("; ", notes);
    }

    private static string? Figure(Metric metric, DateOnly weekStart, IReadOnlyList<Measurement> entries)
    {
        var (now, days) = Weekly(metric, weekStart, entries);
        if (now is not { } value)
        {
            return null;
        }

        var details = new List<string>();
        if (metric.Weekly == WeeklyFigure.Average)
        {
            details.Add(days == 1 ? "1 day logged" : $"average of {days} days");
        }

        if (Weekly(metric, weekStart.AddDays(-7), entries).Value is { } before)
        {
            details.Add($"last week {WithUnit(Number(before), metric.Unit)}, change {Change(value - before)}");
        }

        var figure = WithUnit(Number(value), metric.Unit);
        return details.Count == 0 ? figure : $"{figure} ({string.Join("; ", details)})";
    }

    private static (double? Value, int Days) Weekly(Metric metric, DateOnly weekStart, IReadOnlyList<Measurement> entries)
    {
        var values = new List<double>();
        foreach (var entry in InWeek(metric, weekStart, entries))
        {
            if (double.TryParse(entry.Value, NumberStyles.Float, Invariant, out var number))
            {
                values.Add(number);
            }
        }

        return values.Count == 0 ? (null, 0) : (metric.Weekly == WeeklyFigure.Total ? values.Sum() : values.Average(), values.Count);
    }

    private static string Number(double value) => value.ToString("0.#", Invariant);

    private static string WithUnit(string value, string? unit) => unit is null ? value : $"{value} {unit}";
}

using System.Globalization;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Helpers;

/// <summary>Which routine period applies when, and the words for a routine's exercises.</summary>
public static class RoutinePeriods
{
    /// <summary>
    /// Fills in each period's end (oldest first): its length in weeks, cut short by the next period's start.
    /// A period with no length lasts until the next one (or for good, if it is the last).
    /// </summary>
    public static IReadOnlyList<RoutinePeriod> WithEnds(IReadOnlyList<RoutinePeriod> periods)
    {
        var all = periods.OrderBy(p => p.StartsOn).ToList();
        return all
            .Select((p, i) => p with { EndsOn = Min(Length(p), i + 1 < all.Count ? all[i + 1].StartsOn.AddDays(-1) : DateOnly.MaxValue) })
            .ToList();
    }

    /// <summary>The period running on <paramref name="today"/>, or null between periods.</summary>
    public static RoutinePeriod? Current(IReadOnlyList<RoutinePeriod> periods, DateOnly today) =>
        periods.LastOrDefault(p => p.Contains(today));

    /// <summary>The one to show first: the current period, else the latest one started (finished), else the next one coming.</summary>
    public static RoutinePeriod? Shown(IReadOnlyList<RoutinePeriod> periods, DateOnly today) =>
        Current(periods, today) ?? periods.LastOrDefault(p => p.StartsOn <= today) ?? periods.FirstOrDefault();

    /// <summary>
    /// The id of the routine after the one she did last, in her order, back to the first after the last one. The first when she hasn't
    /// done any of them (a new period, or a workout started without a routine).
    /// </summary>
    public static string? Next(IReadOnlyList<string> routineIds, string? lastRoutineId) =>
        routineIds.Count == 0 ? null : routineIds[(routineIds.ToList().IndexOf(lastRoutineId ?? string.Empty) + 1) % routineIds.Count];

    /// <summary>The period sync copies routines into: the one running today, else the next one to start.</summary>
    public static RoutinePeriod? ForRoutines(IReadOnlyList<RoutinePeriod> periods, DateOnly today) =>
        Current(periods, today) ?? periods.FirstOrDefault(p => p.StartsOn > today);

    /// <summary>"Nov 2 – Dec 27, 2026", or "from Nov 2, 2026" for a period with no end.</summary>
    public static string Dates(RoutinePeriod period) =>
        period.EndsOn == DateOnly.MaxValue
            ? $"from {period.StartsOn.ToString("MMM d, yyyy", CultureInfo.CurrentCulture)}"
            : $"{period.StartsOn.ToString(period.StartsOn.Year == period.EndsOn.Year ? "MMM d" : "MMM d, yyyy", CultureInfo.CurrentCulture)} – {period.EndsOn.ToString("MMM d, yyyy", CultureInfo.CurrentCulture)}";

    /// <summary>
    /// A routine exercise's sets in words, warm-ups apart: "3 × 8–12 reps · 1 warm-up · rest 1:30". Weights are left out on
    /// purpose: she chooses those.
    /// </summary>
    public static string Sets(HevyExercise exercise)
    {
        var parts = new List<string>();
        var working = exercise.Sets.Where(s => s.Type != "warmup").Select(Target).ToList();
        if (working.Count > 0)
        {
            parts.Add(working.Distinct().Count() == 1 ? $"{working.Count} × {working[0]}" : string.Join(", ", working));
        }

        var warmups = exercise.Sets.Count(s => s.Type == "warmup");
        if (warmups > 0)
        {
            parts.Add(warmups == 1 ? "1 warm-up" : $"{warmups} warm-ups");
        }

        if (exercise.RestSeconds is > 0 and var rest)
        {
            parts.Add($"rest {rest / 60}:{rest % 60:00}");
        }

        return string.Join(" · ", parts);
    }

    private static string Target(HevySet set) => set switch
    {
        { RepRange: { Start: { } from, End: { } to } } when from != to => $"{from:0}–{to:0} reps",
        { RepRange.Start: { } reps } => $"{reps:0} reps",
        { Reps: { } reps } => $"{reps:0} reps",
        { DurationSeconds: { } seconds } => $"{seconds:0} s",
        _ => "1 set",
    };

    private static DateOnly Length(RoutinePeriod period) =>
        period.Weeks <= 0 ? DateOnly.MaxValue : period.StartsOn.AddDays((7 * period.Weeks) - 1);

    private static DateOnly Min(DateOnly a, DateOnly b) => a < b ? a : b;
}

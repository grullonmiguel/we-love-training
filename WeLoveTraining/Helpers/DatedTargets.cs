namespace WeLoveTraining.Helpers;

/// <summary>A target and the day it starts; a null value means no target from that day.</summary>
public sealed record DatedTarget(DateOnly StartsOn, int? Value);

/// <summary>Targets change over time: each past day is judged against the target in effect that day, not today's.</summary>
public static class DatedTargets
{
    /// <summary>The target in effect on <paramref name="day"/>: the latest one that started on or before it. Null when none had.</summary>
    public static int? On(IReadOnlyList<DatedTarget> history, DateOnly day) =>
        history.Where(t => t.StartsOn <= day).MaxBy(t => t.StartsOn)?.Value;
}

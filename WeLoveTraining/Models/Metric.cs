namespace WeLoveTraining.Models;

/// <summary>How a week's days become one figure.</summary>
public enum WeeklyFigure
{
    /// <summary>The average over the days that were logged; a day without a value is unknown, not zero.</summary>
    Average,

    /// <summary>The days added up (workouts).</summary>
    Total,

    /// <summary>Free text, listed as written; every other kind is a number.</summary>
    Notes,
}

/// <summary>Something she can log once a day. <see cref="Key"/> is what values are stored under: never change it once used.</summary>
public sealed record Metric(string Key, string Group, string Text, WeeklyFigure Weekly, string? Unit = null, double Min = 0, double Max = 0);

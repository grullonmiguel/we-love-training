using System.Globalization;

namespace WeLoveTraining.Helpers;

/// <summary>Her weeks and the training program's week, from the start day set in Profile and the routine periods.</summary>
public static class Weeks
{
    /// <summary>The day that starts the week holding <paramref name="date"/>.</summary>
    public static DateOnly StartOf(DateOnly date, DayOfWeek firstDay) =>
        date.AddDays(-(((int)date.DayOfWeek - (int)firstDay + 7) % 7));

    /// <summary>The start of this week.</summary>
    public static DateOnly Current(DayOfWeek firstDay) => StartOf(DateOnly.FromDateTime(DateTime.Today), firstDay);

    /// <summary>
    /// "Week 4 of 8 · CHOQUE" from the program's start date and its week types in order, comma-separated.
    /// Null when the program is not set; a short note before it starts and after it ends.
    /// </summary>
    public static string? ProgramStatus(DateOnly? start, string? weekTypes, DateOnly today)
    {
        var types = SplitTypes(weekTypes);
        if (start is not { } first || types.Length == 0)
        {
            return null;
        }

        if (today < first)
        {
            return $"Program starts {first.ToString("MMM d", CultureInfo.CurrentCulture)}";
        }

        var week = (today.DayNumber - first.DayNumber) / 7;
        return week < types.Length ? $"Week {week + 1} of {types.Length} · {types[week]}" : $"{types.Length}-week program done";
    }

    /// <summary>Each program week's first day and type, in order; empty when the program is not set.</summary>
    public static IReadOnlyList<(DateOnly Start, string Type)> ProgramSchedule(DateOnly? start, string? weekTypes) =>
        start is { } first ? SplitTypes(weekTypes).Select((type, i) => (first.AddDays(7 * i), type)).ToList() : [];

    /// <summary>The start of each of the last <paramref name="count"/> weeks, oldest first, ending with the week holding <paramref name="today"/>.</summary>
    public static IReadOnlyList<DateOnly> Last(int count, DateOnly today, DayOfWeek firstDay)
    {
        var current = StartOf(today, firstDay);
        return Enumerable.Range(0, count).Select(i => current.AddDays(-7 * (count - 1 - i))).ToList();
    }

    /// <summary>The week types in order, from her comma-separated list.</summary>
    public static string[] SplitTypes(string? weekTypes) =>
        (weekTypes ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

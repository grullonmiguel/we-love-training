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
    /// "Week 4 of 13 · 9 weeks to go" from a period's first day and length in weeks, so she sees when the next routine is
    /// due. Null without a length; a short note before it starts and after it ends.
    /// </summary>
    public static string? ProgramStatus(DateOnly start, int weeks, DateOnly today)
    {
        if (weeks <= 0)
        {
            return null;
        }

        if (today < start)
        {
            return $"Starts {start.ToString("MMM d", CultureInfo.CurrentCulture)}";
        }

        var week = (today.DayNumber - start.DayNumber) / 7;
        var left = weeks - week - 1;
        return week >= weeks ? $"{weeks}-week period done"
            : $"Week {week + 1} of {weeks} · {left switch { 0 => "last week", 1 => "1 week to go", _ => $"{left} weeks to go" }}";
    }

    /// <summary>The start of each of the last <paramref name="count"/> weeks, oldest first, ending with the week holding <paramref name="today"/>.</summary>
    public static IReadOnlyList<DateOnly> Last(int count, DateOnly today, DayOfWeek firstDay)
    {
        var current = StartOf(today, firstDay);
        return Enumerable.Range(0, count).Select(i => current.AddDays(-7 * (count - 1 - i))).ToList();
    }

    /// <summary>The week types in order, from the comma-separated list older settings files kept; only their count is used now.</summary>
    public static string[] SplitTypes(string? weekTypes) =>
        (weekTypes ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

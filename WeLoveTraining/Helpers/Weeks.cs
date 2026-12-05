using System.Globalization;

namespace WeLoveTraining.Helpers;

/// <summary>Check-in weeks and the training program's week, from the start day and program set in Settings.</summary>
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
        var types = (weekTypes ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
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
}

using System.Globalization;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Helpers;

/// <summary>Body fat measurements in words, for the Home card and its screen-reader text.</summary>
public static class BodyFat
{
    /// <summary>The range a body fat reading can be in; anything outside is a typo.</summary>
    public const double MinPercent = 2;

    public const double MaxPercent = 70;

    /// <summary>"Latest 27.5% on Oct 3, 2026 · down 1.2 points since Mar 2, 2026". Null with no measurements.</summary>
    public static string? Summary(IReadOnlyList<BodyFatEntry> oldestFirst)
    {
        if (oldestFirst.Count == 0)
        {
            return null;
        }

        var latest = oldestFirst[^1];
        var text = $"Latest {Percent(latest.Percent)} on {Day(latest.MeasuredOn)}";
        if (oldestFirst.Count == 1)
        {
            return text;
        }

        return $"{text} · {Change(oldestFirst[^2], latest).Text}";
    }

    /// <summary>The change from one measurement to the next, in percentage points.</summary>
    public static ChangeNote Change(BodyFatEntry before, BodyFatEntry latest)
    {
        var change = Math.Round(latest.Percent - before.Percent, 1);
        return new(Math.Sign(change), Points(Math.Abs(change)), $"since {Day(before.MeasuredOn)}");
    }

    /// <summary>"27.5%".</summary>
    public static string Percent(double value) => $"{value.ToString("0.#", CultureInfo.CurrentCulture)}%";

    public static string Day(DateOnly day) => day.ToString("MMM d, yyyy", CultureInfo.CurrentCulture);

    private static string Points(double value) => $"{value.ToString("0.#", CultureInfo.CurrentCulture)} {(value == 1 ? "point" : "points")}";
}

using System.Globalization;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Helpers;

/// <summary>One week's body weight and the 4-week average ending that week.</summary>
public sealed record WeightPoint(DateOnly Week, double Lbs, double Average);

/// <summary>
/// Body weight over time for the Check-in page's chart. The 4-week average evens out normal week-to-week swings, so a
/// single heavy or light week doesn't look like progress or failure.
/// </summary>
public static class WeightTrend
{
    /// <summary>Weeks with a weight, oldest first. Each average covers that week's weight and any from the three weeks before.</summary>
    public static IReadOnlyList<WeightPoint> Build(IEnumerable<CheckInSummary> checkIns)
    {
        var weights = new List<(DateOnly Week, double Lbs)>();
        foreach (var checkIn in checkIns)
        {
            if (double.TryParse(checkIn.BodyWeight, NumberStyles.Float, CultureInfo.InvariantCulture, out var lbs))
            {
                weights.Add((checkIn.WeekStart, lbs));
            }
        }

        weights.Sort((a, b) => a.Week.CompareTo(b.Week));
        return weights
            .Select(w => new WeightPoint(
                w.Week,
                w.Lbs,
                weights.Where(o => o.Week > w.Week.AddDays(-28) && o.Week <= w.Week).Average(o => o.Lbs)))
            .ToList();
    }

    /// <summary>The chart in one line (also what a screen reader hears): latest weight, its average, and the change since the first. Null with no weights.</summary>
    public static string? Summary(IReadOnlyList<WeightPoint> points)
    {
        if (points.Count == 0)
        {
            return null;
        }

        var first = points[0];
        var latest = points[^1];
        var text = $"Latest {Lbs(latest.Lbs)} · 4-week average {Lbs(latest.Average)}";
        if (points.Count == 1)
        {
            return text;
        }

        return $"{text} · {ChangeSince(first, latest)}";
    }

    /// <summary>"down 0.9 lbs since Nov 16", "up 1.2 lbs since ..." or "no change since ...".</summary>
    public static string ChangeSince(WeightPoint from, WeightPoint to)
    {
        var change = Math.Round(to.Lbs - from.Lbs, 1);
        var direction = change switch
        {
            < 0 => $"down {Lbs(-change)}",
            > 0 => $"up {Lbs(change)}",
            _ => "no change",
        };
        return $"{direction} since {from.Week.ToString("MMM d", CultureInfo.CurrentCulture)}";
    }

    /// <summary>A weight for display: "146.1 lbs".</summary>
    public static string Lbs(double value) => $"{value.ToString("0.#", CultureInfo.CurrentCulture)} lbs";
}

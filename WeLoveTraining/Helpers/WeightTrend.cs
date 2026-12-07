using System.Globalization;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Helpers;

/// <summary>One week's body weight and the 4-week average ending that week.</summary>
public sealed record WeightPoint(DateOnly Week, double Lbs, double Average);

/// <summary>A change between two readings, split so the Home cards can color the arrow: Direction is -1, 0 or 1.</summary>
public sealed record ChangeNote(int Direction, string Amount, string Since)
{
    /// <summary>"down 0.9 lbs since Nov 16", "up 1.2 lbs since ..." or "no change since ...".</summary>
    public string Text => $"{Direction switch { < 0 => $"down {Amount}", > 0 => $"up {Amount}", _ => "no change" }} {Since}";
}

/// <summary>
/// Body weight (and the waist and hips measurements) over time for the Home page's charts. The 4-week average evens out normal week-to-week swings, so a
/// single heavy or light week doesn't look like progress or failure.
/// </summary>
public static class WeightTrend
{
    /// <summary>Weeks with a weight, oldest first. Each average covers that week's weight and any from the three weeks before.</summary>
    public static IReadOnlyList<WeightPoint> Build(IEnumerable<CheckInSummary> checkIns) =>
        Build(checkIns.Select(c => (c.WeekStart, c.BodyWeight ?? string.Empty)));

    /// <summary>The same for any number answer (waist, hips), from its stored values; values that aren't numbers are skipped.</summary>
    public static IReadOnlyList<WeightPoint> Build(IEnumerable<(DateOnly WeekStart, string Value)> answers)
    {
        var weights = new List<(DateOnly Week, double Lbs)>();
        foreach (var (week, value) in answers)
        {
            if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
            {
                weights.Add((week, number));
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
    public static string? Summary(IReadOnlyList<WeightPoint> points, string unit = "lbs")
    {
        if (points.Count == 0)
        {
            return null;
        }

        var first = points[0];
        var latest = points[^1];
        var text = $"Latest {Amount(latest.Lbs, unit)} · 4-week average {Amount(latest.Average, unit)}";
        if (points.Count == 1)
        {
            return text;
        }

        return $"{text} · {ChangeSince(first, latest, unit)}";
    }

    /// <summary>"down 0.9 lbs since Nov 16", "up 1.2 lbs since ..." or "no change since ...".</summary>
    public static string ChangeSince(WeightPoint from, WeightPoint to, string unit = "lbs") => Change(from, to, unit).Text;

    public static ChangeNote Change(WeightPoint from, WeightPoint to, string unit = "lbs")
    {
        var change = Math.Round(to.Lbs - from.Lbs, 1);
        return new(Math.Sign(change), Amount(Math.Abs(change), unit), $"since {from.Week.ToString("MMM d", CultureInfo.CurrentCulture)}");
    }

    /// <summary>A weight for display: "146.1 lbs".</summary>
    public static string Lbs(double value) => Amount(value, "lbs");

    /// <summary>An amount for display: "30.5 in".</summary>
    public static string Amount(double value, string unit) => $"{value.ToString("0.#", CultureInfo.CurrentCulture)} {unit}";
}

using System.Globalization;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Helpers;

/// <summary>Average protein, carbs and fat per logged day in one week.</summary>
public sealed record WeeklyMacros(DateOnly Week, double Protein, double Carbs, double Fat);

/// <summary>
/// The Nutrition page's numbers. Each day is judged against the target in effect that day (<see cref="DatedTargets"/>);
/// days with no target don't count either way.
/// </summary>
public static class NutritionStats
{
    /// <summary>Calories count as on target within this share of the target, either way.</summary>
    public const double CalorieTolerance = 0.10;

    /// <summary>Calories within 10% of the day's target.</summary>
    public static bool CaloriesOnTarget(double calories, int target) => Math.Abs(calories - target) <= target * CalorieTolerance;

    /// <summary>Protein at or above the day's target.</summary>
    public static bool ProteinOnTarget(double protein, int target) => protein >= target;

    /// <summary>
    /// "On target 18 of 26 days (69%)", or null when no logged day had a target.
    /// </summary>
    public static string? Adherence(IEnumerable<(double Value, int? Target)> days, Func<double, int, bool> onTarget)
    {
        var judged = days.Where(d => d.Target is not null).ToList();
        if (judged.Count == 0)
        {
            return null;
        }

        var met = judged.Count(d => onTarget(d.Value, d.Target!.Value));
        return $"On target {met} of {judged.Count} days ({(double)met / judged.Count:0%})";
    }

    /// <summary>Average grams per logged day in each of <paramref name="weeks"/>; a week with nothing logged is all zeros.</summary>
    public static IReadOnlyList<WeeklyMacros> Weekly(IReadOnlyList<NutritionDay> days, IReadOnlyList<DateOnly> weeks, DayOfWeek firstDay) =>
        weeks
            .Select(week =>
            {
                var logged = days.Where(d => Weeks.StartOf(d.Date, firstDay) == week).ToList();
                return logged.Count == 0
                    ? new WeeklyMacros(week, 0, 0, 0)
                    : new WeeklyMacros(week, logged.Average(d => d.Protein), logged.Average(d => d.Carbs), logged.Average(d => d.Fat));
            })
            .ToList();

    /// <summary>"Average 1,812 kcal a day over 26 logged days · target 1,800 kcal". Also the chart's screen-reader text.</summary>
    public static string Summary(IReadOnlyList<double> values, string unit, int? currentTarget)
    {
        if (values.Count == 0)
        {
            return "Nothing logged yet.";
        }

        var text = $"Average {values.Average().ToString("#,0", CultureInfo.CurrentCulture)} {unit} a day over {values.Count} logged days";
        return currentTarget is { } target
            ? $"{text} · target {target.ToString("#,0", CultureInfo.CurrentCulture)} {unit}"
            : $"{text} · no target set (Settings)";
    }
}

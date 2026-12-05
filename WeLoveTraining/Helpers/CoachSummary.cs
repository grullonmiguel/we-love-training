using System.Globalization;
using System.Text;
using WeLoveTraining.Models;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Helpers;

/// <summary>
/// The weekly summary she pastes into her AI coach: the coaching rules, her targets and safety notes, then the week's
/// check-in answers, with last week's number beside each number answer. Plain text with no name or other identifying details.
/// Numbers use the invariant culture (a dot for decimals), the same as they are stored.
/// </summary>
public static class CoachSummary
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    /// <param name="weights">Every week's body weight with its 4-week average (<see cref="WeightTrend.Build(IEnumerable{CheckInSummary})"/>); weeks after <paramref name="weekStart"/> are ignored.</param>
    /// <param name="calorieTarget">The calorie target in effect that week; <paramref name="proteinTarget"/> the same for protein.</param>
    /// <param name="bodyFat">Every body fat measurement, oldest first; the latest one up to the end of the week is included.</param>
    public static string Build(
        DateOnly weekStart,
        CheckIn? week,
        CheckIn? previousWeek,
        AppSettings settings,
        IReadOnlyList<WeightPoint> weights,
        int? calorieTarget = null,
        int? proteinTarget = null,
        IReadOnlyList<BodyFatEntry>? bodyFat = null)
    {
        var text = new StringBuilder();
        var status = week?.SubmittedAt is null ? "draft, not submitted yet" : "submitted";
        text.AppendLine(Invariant, $"Weekly check-in for the week of {weekStart:MMMM d, yyyy} ({status})");
        text.AppendLine();
        text.AppendLine("You are my personal trainer and nutrition coach. Read my weekly check-in below and reply with how the week went, "
            + "what went well, what to focus on next week, and any questions you have for me. Never prescribe weights; I choose "
            + "those myself. Follow my safety notes. This is not medical advice.");

        text.AppendLine();
        text.AppendLine("Targets");
        text.AppendLine(Invariant, $"- Calories: {(calorieTarget is { } kcal ? $"{kcal} kcal per day" : "not set")}");
        text.AppendLine(Invariant, $"- Protein: {(proteinTarget is { } grams ? $"{grams} g per day" : "not set")}");
        text.AppendLine(Invariant, $"- Strength sessions: {settings.StrengthDaysPerWeek} per week");

        text.AppendLine();
        text.AppendLine("Safety notes");
        text.AppendLine(string.IsNullOrWhiteSpace(settings.SafetyNotes) ? "None." : settings.SafetyNotes.Trim());

        AppendWeightTrend(text, weights.Where(w => w.Week <= weekStart).ToList());
        AppendBodyFat(text, bodyFat?.Where(b => b.MeasuredOn < weekStart.AddDays(7)).ToList() ?? []);

        var unanswered = new List<string>();
        foreach (var group in CheckInQuestions.All.GroupBy(q => q.Group))
        {
            var lines = new List<string>();
            foreach (var question in group)
            {
                var value = week?.Answers.GetValueOrDefault(question.Key);
                if (string.IsNullOrWhiteSpace(value))
                {
                    unanswered.Add(question.Text);
                    continue;
                }

                lines.Add($"- {question.Text}: {Describe(question, value, previousWeek?.Answers.GetValueOrDefault(question.Key))}");
            }

            // A group with nothing answered gets no heading; its questions are listed under "Not answered".
            if (lines.Count > 0)
            {
                text.AppendLine();
                text.AppendLine(group.Key);
                lines.ForEach(line => text.AppendLine(line));
            }
        }

        if (unanswered.Count > 0)
        {
            text.AppendLine();
            text.AppendLine($"Not answered: {string.Join(", ", unanswered)}");
        }

        return text.ToString().TrimEnd();
    }

    // The trend, not just last week: one heavy or light week means little next to the 4-week average.
    private static void AppendWeightTrend(StringBuilder text, IReadOnlyList<WeightPoint> weights)
    {
        if (weights.Count == 0)
        {
            return;
        }

        var latest = weights[^1];
        text.AppendLine();
        text.AppendLine("Weight trend (one weigh-in per week)");
        text.AppendLine(Invariant, $"- Latest: {latest.Lbs:0.#} lbs (week of {latest.Week:MMM d})");

        var average = $"- 4-week average: {latest.Average.ToString("0.#", Invariant)} lbs";
        var monthAgo = weights.LastOrDefault(w => w.Week <= latest.Week.AddDays(-28));
        text.AppendLine(monthAgo is null
            ? average
            : $"{average} (4 weeks earlier {monthAgo.Average.ToString("0.#", Invariant)} lbs, change {Change(latest.Average - monthAgo.Average)})");

        if (weights.Count > 1)
        {
            text.AppendLine(Invariant, $"- Change since the first weigh-in ({weights[0].Week:MMM d}): {Change(latest.Lbs - weights[0].Lbs)} lbs");
        }
    }

    // Measured now and then, not weekly: the latest one with its date, and the change since the one before.
    private static void AppendBodyFat(StringBuilder text, IReadOnlyList<BodyFatEntry> measurements)
    {
        if (measurements.Count == 0)
        {
            return;
        }

        var latest = measurements[^1];
        var line = $"- Body fat: {latest.Percent.ToString("0.#", Invariant)}% on {latest.MeasuredOn.ToString("MMM d, yyyy", Invariant)}";
        if (!string.IsNullOrWhiteSpace(latest.Method))
        {
            line += $" ({latest.Method.Trim()})";
        }

        if (measurements.Count > 1)
        {
            var before = measurements[^2];
            line += $", change {Change(latest.Percent - before.Percent)} points since {before.MeasuredOn.ToString("MMM d, yyyy", Invariant)}";
        }

        text.AppendLine();
        text.AppendLine("Body fat (measured now and then, not weekly)");
        text.AppendLine(line);
    }

    private static string Change(double change) => change.ToString("+0.#;-0.#;0", Invariant);

    private static string Describe(CheckInQuestion question, string value, string? lastWeek) => question.Kind switch
    {
        AnswerKind.Scale => $"{value} of 5 (1 = {question.LowLabel}, 5 = {question.HighLabel})",
        AnswerKind.Number => WithUnit(value, question.Unit) + LastWeek(value, lastWeek, question.Unit),
        // One line per answer keeps the list readable for the AI.
        _ => value.Trim().ReplaceLineEndings(" "),
    };

    private static string LastWeek(string value, string? lastWeek, string? unit)
    {
        if (!double.TryParse(value, NumberStyles.Float, Invariant, out var now)
            || !double.TryParse(lastWeek, NumberStyles.Float, Invariant, out var before))
        {
            return string.Empty;
        }

        return $" (last week {WithUnit(lastWeek!, unit)}, change {Change(now - before)})";
    }

    private static string WithUnit(string value, string? unit) => unit is null ? value : $"{value} {unit}";
}

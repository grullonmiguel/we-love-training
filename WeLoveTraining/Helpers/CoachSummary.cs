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

    public static string Build(DateOnly weekStart, CheckIn? week, CheckIn? previousWeek, AppSettings settings)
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
        text.AppendLine(Invariant, $"- Calories: {(settings.CalorieTarget is { } kcal ? $"{kcal} kcal per day" : "not set")}");
        text.AppendLine(Invariant, $"- Protein: {(settings.ProteinTarget is { } grams ? $"{grams} g per day" : "not set")}");
        text.AppendLine(Invariant, $"- Strength sessions: {settings.StrengthDaysPerWeek} per week");

        text.AppendLine();
        text.AppendLine("Safety notes");
        text.AppendLine(string.IsNullOrWhiteSpace(settings.SafetyNotes) ? "None." : settings.SafetyNotes.Trim());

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

        var change = (now - before).ToString("+0.#;-0.#;0", Invariant);
        return $" (last week {WithUnit(lastWeek!, unit)}, change {change})";
    }

    private static string WithUnit(string value, string? unit) => unit is null ? value : $"{value} {unit}";
}

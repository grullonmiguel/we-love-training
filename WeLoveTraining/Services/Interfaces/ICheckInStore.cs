namespace WeLoveTraining.Services.Interfaces;

/// <summary>One week's check-in: answers by question key (numbers as invariant-culture text), and when it was submitted.</summary>
public sealed record CheckIn(DateOnly WeekStart, DateTime? SubmittedAt, IReadOnlyDictionary<string, string?> Answers);

/// <summary>One line of the check-in history: the week, when it was submitted, and the body weight answer as stored.</summary>
public sealed record CheckInSummary(DateOnly WeekStart, DateTime? SubmittedAt, string? BodyWeight);

/// <summary>Weekly check-ins. There is at most one per week, identified by the Monday that starts it.</summary>
public interface ICheckInStore
{
    /// <summary>The check-in for that week, or null if nothing was answered yet.</summary>
    CheckIn? Get(DateOnly weekStart);

    /// <summary>Every saved check-in, newest week first.</summary>
    IReadOnlyList<CheckInSummary> List();

    /// <summary>One question's answer in every week that has it, oldest week first (values as stored).</summary>
    IReadOnlyList<(DateOnly WeekStart, string Value)> AnswerHistory(string questionKey);

    /// <summary>Saves one answer right away (a draft until <see cref="Submit"/>). An empty value clears the answer.</summary>
    void SaveAnswer(DateOnly weekStart, string questionKey, string? value);

    void Submit(DateOnly weekStart);
}

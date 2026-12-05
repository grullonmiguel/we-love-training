namespace WeLoveTraining.Services.Interfaces;

/// <summary>One week's check-in: answers by question key (numbers as invariant-culture text), and when it was submitted.</summary>
public sealed record CheckIn(DateOnly WeekStart, DateTime? SubmittedAt, IReadOnlyDictionary<string, string?> Answers);

/// <summary>Weekly check-ins. There is at most one per week, identified by the Monday that starts it.</summary>
public interface ICheckInStore
{
    /// <summary>The check-in for that week, or null if nothing was answered yet.</summary>
    CheckIn? Get(DateOnly weekStart);

    /// <summary>Saves one answer right away (a draft until <see cref="Submit"/>). An empty value clears the answer.</summary>
    void SaveAnswer(DateOnly weekStart, string questionKey, string? value);

    void Submit(DateOnly weekStart);
}

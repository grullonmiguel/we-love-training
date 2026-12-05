namespace WeLoveTraining.Models;

public enum AnswerKind
{
    /// <summary>A number within <see cref="CheckInQuestion.Min"/> and <see cref="CheckInQuestion.Max"/>, in <see cref="CheckInQuestion.Unit"/>.</summary>
    Number,

    /// <summary>1 to 5, described by <see cref="CheckInQuestion.LowLabel"/> and <see cref="CheckInQuestion.HighLabel"/>.</summary>
    Scale,

    Text,
}

/// <summary>One weekly check-in question. <see cref="Key"/> is what answers are stored under: never change it once used.</summary>
public sealed record CheckInQuestion(
    string Key,
    string Group,
    string Text,
    AnswerKind Kind,
    string? Unit = null,
    double Min = 0,
    double Max = 0,
    string? LowLabel = null,
    string? HighLabel = null,
    bool Optional = false);

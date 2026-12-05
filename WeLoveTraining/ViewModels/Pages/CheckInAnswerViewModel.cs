using System.ComponentModel.DataAnnotations;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using WeLoveTraining.Models;

namespace WeLoveTraining.ViewModels.Pages;

/// <summary>
/// One question on the check-in form and its answer as typed. Numbers are typed in the user's culture (a decimal comma
/// works) and saved in invariant culture. A valid change is saved at once through the callback.
/// </summary>
public sealed partial class CheckInAnswerViewModel : ObservableValidator
{
    private readonly Action<string, string?> _save;
    private readonly bool _loaded;

    public CheckInAnswerViewModel(CheckInQuestion question, string? storedValue, Action<string, string?> save)
    {
        Question = question;
        _save = save;
        Value = question.Kind == AnswerKind.Number && double.TryParse(storedValue, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
            ? number.ToString(CultureInfo.CurrentCulture)
            : storedValue ?? string.Empty;
        _loaded = true;
    }

    public static IReadOnlyList<string> ScaleOptions { get; } = ["1", "2", "3", "4", "5"];

    public CheckInQuestion Question { get; }

    public string Hint => Question.Optional ? $"{Question.Text} (optional)" : Question.Text;

    public bool IsAnswered => !string.IsNullOrWhiteSpace(Value);

    /// <summary>Set by Submit: from then on an unanswered required question shows an error.</summary>
    public bool ShowRequired { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAnswered))]
    [CustomValidation(typeof(CheckInAnswerViewModel), nameof(ValidateValue))]
    private string value = string.Empty;

    /// <summary>Turns on the "required" check and returns whether this answer can be submitted.</summary>
    public bool CheckForSubmit()
    {
        ShowRequired = true;
        ValidateProperty(Value, nameof(Value));
        return !HasErrors;
    }

    partial void OnValueChanged(string value)
    {
        if (!_loaded)
        {
            return;
        }

        ValidateProperty(value, nameof(Value));
        if (HasErrors)
        {
            return;
        }

        var stored = Question.Kind == AnswerKind.Number && double.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out var number)
            ? number.ToString(CultureInfo.InvariantCulture)
            : value;
        _save(Question.Key, stored);
    }

    public static ValidationResult? ValidateValue(string? value, ValidationContext context)
    {
        var answer = (CheckInAnswerViewModel)context.ObjectInstance;
        var question = answer.Question;

        if (string.IsNullOrWhiteSpace(value))
        {
            return answer.ShowRequired && !question.Optional ? new ValidationResult("Please answer this question.") : ValidationResult.Success;
        }

        if (question.Kind != AnswerKind.Number)
        {
            return ValidationResult.Success;
        }

        if (!double.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out var number))
        {
            return new ValidationResult("Enter a number.");
        }

        return number < question.Min || number > question.Max
            ? new ValidationResult($"Enter a number from {question.Min:N0} to {question.Max:N0}.")
            : ValidationResult.Success;
    }
}

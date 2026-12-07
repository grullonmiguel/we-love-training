using System.ComponentModel.DataAnnotations;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WeLoveTraining.Models;

namespace WeLoveTraining.ViewModels.Pages;

/// <summary>
/// One metric's value for the day on the Log page, as typed. Numbers are typed in the user's culture (a decimal comma
/// works) and saved in invariant culture. A valid change is saved at once through the callback.
/// </summary>
public sealed partial class LogEntryViewModel : ObservableValidator
{
    private readonly Action<string, string?> _save;
    private readonly bool _loaded;

    public LogEntryViewModel(Metric metric, string? storedValue, Action<string, string?> save)
    {
        Metric = metric;
        _save = save;
        Value = IsNumber && double.TryParse(storedValue, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
            ? number.ToString(CultureInfo.CurrentCulture)
            : storedValue ?? string.Empty;
        _loaded = true;
    }

    public Metric Metric { get; }

    public bool IsNumber => Metric.Weekly != WeeklyFigure.Notes;

    /// <summary>Water is counted up through the day, so it gets a button.</summary>
    public bool CanAddGlass => Metric.Key == Metrics.WaterKey;

    [ObservableProperty]
    [CustomValidation(typeof(LogEntryViewModel), nameof(ValidateValue))]
    private string value = string.Empty;

    [RelayCommand]
    private void AddGlass()
    {
        var glasses = 0d;
        if (string.IsNullOrWhiteSpace(Value) || double.TryParse(Value, NumberStyles.Float, CultureInfo.CurrentCulture, out glasses))
        {
            Value = (glasses + 1).ToString(CultureInfo.CurrentCulture);
        }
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

        var stored = IsNumber && double.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out var number)
            ? number.ToString(CultureInfo.InvariantCulture)
            : value;
        _save(Metric.Key, stored);
    }

    public static ValidationResult? ValidateValue(string? value, ValidationContext context)
    {
        var entry = (LogEntryViewModel)context.ObjectInstance;
        if (string.IsNullOrWhiteSpace(value) || !entry.IsNumber)
        {
            return ValidationResult.Success;
        }

        if (!double.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out var number))
        {
            return new ValidationResult("Enter a number.");
        }

        return number < entry.Metric.Min || number > entry.Metric.Max
            ? new ValidationResult($"Enter a number from {entry.Metric.Min:N0} to {entry.Metric.Max:N0}.")
            : ValidationResult.Success;
    }
}

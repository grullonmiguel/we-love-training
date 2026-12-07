using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WeLoveTraining.Models;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.ViewModels.Dialogs;

/// <summary>
/// Adds one day's value of a <see cref="Metric"/>, today unless she picks an earlier day. Save checks the day isn't in the
/// future and a number is in the metric's range; the value is returned in invariant culture, as stored. With
/// <paramref name="valueOn"/> (the Log page), the chosen day's saved value is filled in, and clearing it returns an empty
/// value, which removes it.
/// </summary>
public sealed partial class MeasurementDialogViewModel(Metric metric, Func<DateOnly, string?>? valueOn = null) : DialogViewModelBase<Measurement?>
{
    public Metric Metric { get; } = metric;

    public override string Title => Metric.Text;

    public bool IsNotes => Metric.Weekly == WeeklyFigure.Notes;

    /// <summary>Water is counted up through the day, so it gets a button.</summary>
    public bool CanAddGlass => Metric.Key == Metrics.WaterKey;

    // DatePicker works in DateTime; the value keeps the date only.
    [ObservableProperty]
    private DateTime? measuredOn = DateTime.Today;

    [ObservableProperty]
    private string amount = Shown(metric, valueOn?.Invoke(DateOnly.FromDateTime(DateTime.Today)));

    /// <summary>The error banner's text; null hides it.</summary>
    [ObservableProperty]
    private string? errorMessage;

    partial void OnAmountChanged(string value) => ErrorMessage = null;

    partial void OnMeasuredOnChanged(DateTime? value)
    {
        if (valueOn is not null && value is { } day && day.Date <= DateTime.Today)
        {
            Amount = Shown(Metric, valueOn(DateOnly.FromDateTime(day)));
        }

        ErrorMessage = null;
    }

    [RelayCommand]
    private void AddGlass()
    {
        var glasses = 0d;
        if (string.IsNullOrWhiteSpace(Amount) || double.TryParse(Amount, NumberStyles.Float, CultureInfo.CurrentCulture, out glasses))
        {
            Amount = (glasses + 1).ToString(CultureInfo.CurrentCulture);
        }
    }

    [RelayCommand]
    private void Save()
    {
        if (MeasuredOn is not { } day || day.Date > DateTime.Today)
        {
            ErrorMessage = "Choose the day you measured it (today or earlier).";
            return;
        }

        var date = DateOnly.FromDateTime(day);
        var text = Amount.Trim();
        if (text.Length == 0 && valueOn?.Invoke(date) is not null)
        {
            Close(new Measurement(Metric.Key, date, string.Empty));
            return;
        }

        if (IsNotes)
        {
            if (text.Length == 0)
            {
                ErrorMessage = "Write a note.";
                return;
            }

            Close(new Measurement(Metric.Key, date, text));
            return;
        }

        // Typed in her own number format.
        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out var value)
            || value < Metric.Min || value > Metric.Max)
        {
            ErrorMessage = $"Enter a number from {Metric.Min:N0} to {Metric.Max:N0}.";
            return;
        }

        Close(new Measurement(Metric.Key, date, value.ToString(CultureInfo.InvariantCulture)));
    }

    // Numbers are stored in invariant culture and shown in hers.
    private static string Shown(Metric metric, string? stored) =>
        metric.Weekly != WeeklyFigure.Notes && double.TryParse(stored, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
            ? number.ToString(CultureInfo.CurrentCulture)
            : stored ?? string.Empty;
}

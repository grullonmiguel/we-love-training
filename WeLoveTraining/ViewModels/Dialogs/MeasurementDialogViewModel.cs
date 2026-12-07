using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WeLoveTraining.Models;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.ViewModels.Dialogs;

/// <summary>
/// Adds one day's value of a number <see cref="Metric"/> (body weight, waist), laid out like the body fat dialog. Save checks
/// the day isn't in the future and the number is in the metric's range; the value is returned in invariant culture, as stored.
/// </summary>
public sealed partial class MeasurementDialogViewModel(Metric metric) : DialogViewModelBase<Measurement?>
{
    public Metric Metric { get; } = metric;

    public override string Title => $"Add your {Metric.Text.ToLowerInvariant()}";

    // DatePicker works in DateTime; the value keeps the date only.
    [ObservableProperty]
    private DateTime? measuredOn = DateTime.Today;

    [ObservableProperty]
    private string amount = string.Empty;

    /// <summary>The error banner's text; null hides it.</summary>
    [ObservableProperty]
    private string? errorMessage;

    partial void OnAmountChanged(string value) => ErrorMessage = null;

    partial void OnMeasuredOnChanged(DateTime? value) => ErrorMessage = null;

    [RelayCommand]
    private void Save()
    {
        if (MeasuredOn is not { } day || day.Date > DateTime.Today)
        {
            ErrorMessage = "Choose the day you measured it (today or earlier).";
            return;
        }

        // Typed in her own number format, as on the Log page.
        if (!double.TryParse(Amount.Trim(), NumberStyles.Float, CultureInfo.CurrentCulture, out var value)
            || value < Metric.Min || value > Metric.Max)
        {
            ErrorMessage = $"Enter a number from {Metric.Min:N0} to {Metric.Max:N0}.";
            return;
        }

        Close(new Measurement(Metric.Key, DateOnly.FromDateTime(day), value.ToString(CultureInfo.InvariantCulture)));
    }
}

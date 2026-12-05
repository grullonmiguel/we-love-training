using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WeLoveTraining.Helpers;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.ViewModels.Dialogs;

/// <summary>
/// Adds a body fat measurement: the day (today unless she changes it), the percentage and, optionally, how it was measured.
/// Save checks the day isn't in the future and the percentage is in range; a problem shows in the error banner.
/// </summary>
public sealed partial class BodyFatDialogViewModel : DialogViewModelBase<BodyFatEntry?>
{
    public override string Title => "Add a body fat measurement";

    // DatePicker works in DateTime; the entry keeps the date only.
    [ObservableProperty]
    private DateTime? measuredOn = DateTime.Today;

    [ObservableProperty]
    private string percent = string.Empty;

    [ObservableProperty]
    private string method = string.Empty;

    /// <summary>The error banner's text; null hides it.</summary>
    [ObservableProperty]
    private string? errorMessage;

    partial void OnPercentChanged(string value) => ErrorMessage = null;

    partial void OnMeasuredOnChanged(DateTime? value) => ErrorMessage = null;

    [RelayCommand]
    private void Save()
    {
        if (MeasuredOn is not { } day || day.Date > DateTime.Today)
        {
            ErrorMessage = "Choose the day you measured it (today or earlier).";
            return;
        }

        // Typed in her own number format, the same as the check-in's number answers.
        if (!double.TryParse(Percent.Trim().TrimEnd('%'), NumberStyles.Float, CultureInfo.CurrentCulture, out var value)
            || value < BodyFat.MinPercent || value > BodyFat.MaxPercent)
        {
            ErrorMessage = $"Enter a percentage from {BodyFat.MinPercent} to {BodyFat.MaxPercent}.";
            return;
        }

        Close(new BodyFatEntry(DateOnly.FromDateTime(day), Math.Round(value, 1), Method.Trim()));
    }
}

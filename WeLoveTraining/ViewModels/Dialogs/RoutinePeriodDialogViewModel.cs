using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.ViewModels.Dialogs;

/// <summary>
/// Adds a routine period, or changes one: its name, first day and length in weeks. Save checks each is filled in; a
/// problem shows in the error banner. The result's end is worked out by the store.
/// </summary>
public sealed partial class RoutinePeriodDialogViewModel : DialogViewModelBase<RoutinePeriod?>
{
    private readonly long _id;

    /// <summary>Changes <paramref name="period"/>, or starts a new one on <paramref name="newStart"/> when it is null.</summary>
    public RoutinePeriodDialogViewModel(RoutinePeriod? period, DateOnly newStart)
    {
        _id = period?.Id ?? 0;
        Title = period is null ? "New routine period" : "Change this routine period";
        name = period?.Name ?? string.Empty;
        startsOn = (period?.StartsOn ?? newStart).ToDateTime(TimeOnly.MinValue);
        weeks = period is { Weeks: > 0 } ? period.Weeks : null;
    }

    public override string Title { get; }

    public bool IsNew => _id == 0;

    [ObservableProperty]
    private string name;

    // DatePicker works in DateTime; the period keeps the date only.
    [ObservableProperty]
    private DateTime? startsOn;

    [ObservableProperty]
    private int? weeks;

    /// <summary>The error banner's text; null hides it.</summary>
    [ObservableProperty]
    private string? errorMessage;

    partial void OnNameChanged(string value) => ErrorMessage = null;

    partial void OnStartsOnChanged(DateTime? value) => ErrorMessage = null;

    partial void OnWeeksChanged(int? value) => ErrorMessage = null;

    [RelayCommand]
    private void Save()
    {
        ErrorMessage = string.IsNullOrWhiteSpace(Name) ? "Give the period a name, for example \"Program 2\"."
            : StartsOn is null ? "Choose the period's first day."
            : Weeks is not (>= 1 and <= 104) ? "Enter how many weeks the period lasts, from 1 to 104."
            : null;
        if (ErrorMessage is null)
        {
            Close(new RoutinePeriod(_id, Name.Trim(), DateOnly.FromDateTime(StartsOn!.Value), Weeks!.Value, DateOnly.MaxValue));
        }
    }
}

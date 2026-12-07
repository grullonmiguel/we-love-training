using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging;
using WeLoveTraining.Helpers;
using WeLoveTraining.Models;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.ViewModels.Pages;

/// <summary>Her name, targets, week start and safety notes. Every change is saved as soon as it is valid.</summary>
public sealed partial class ProfileViewModel : PageViewModelBase
{
    private readonly ISettingsService _settings;
    private readonly ITargetStore _targets;
    private readonly ISnackbarService _snackbar;
    private readonly ILogger<ProfileViewModel> _logger;
    private readonly bool _loaded;

    public ProfileViewModel(
        ISettingsService settings,
        ITargetStore targets,
        ISnackbarService snackbar,
        ILogger<ProfileViewModel> logger)
    {
        _settings = settings;
        _targets = targets;
        _snackbar = snackbar;
        _logger = logger;

        var current = settings.Current;
        var today = DateOnly.FromDateTime(DateTime.Today);
        CalorieTarget = DatedTargets.On(targets.History(TargetKind.Calories), today);
        ProteinTarget = DatedTargets.On(targets.History(TargetKind.Protein), today);
        UserName = current.UserName;
        WeekStartDay = current.WeekStartDay;
        SafetyNotes = current.SafetyNotes;
        _loaded = true;
    }

    public override string Title => "Profile";

    // Starts fresh on every visit: every field is re-read from the saved settings each time.
    public override bool KeepAlive => false;

    [ObservableProperty]
    [Range(500, 6000, ErrorMessage = "Enter a number from 500 to 6000, or leave it empty.")]
    private int? calorieTarget;

    [ObservableProperty]
    [Range(20, 400, ErrorMessage = "Enter a number from 20 to 400, or leave it empty.")]
    private int? proteinTarget;

    [ObservableProperty]
    private string userName = string.Empty;

    [ObservableProperty]
    private string safetyNotes = string.Empty;

    /// <summary>Every day of the week, Monday first, with its name in her language.</summary>
    public IReadOnlyList<KeyValuePair<DayOfWeek, string>> WeekStartOptions { get; } =
        Enumerable.Range(1, 7).Select(i => (DayOfWeek)(i % 7))
            .Select(d => new KeyValuePair<DayOfWeek, string>(d, System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.GetDayName(d)))
            .ToList();

    [ObservableProperty]
    private DayOfWeek weekStartDay;

    // A change applies from today; earlier days keep the target they had.
    partial void OnCalorieTargetChanged(int? value) => SaveTargetIfValid(value, nameof(CalorieTarget), TargetKind.Calories);

    partial void OnProteinTargetChanged(int? value) => SaveTargetIfValid(value, nameof(ProteinTarget), TargetKind.Protein);

    partial void OnUserNameChanged(string value) => SaveIfValid(value, nameof(UserName), s => s.UserName = value.Trim());

    partial void OnWeekStartDayChanged(DayOfWeek value) => SaveIfValid(value, nameof(WeekStartDay), s => s.WeekStartDay = value);

    partial void OnSafetyNotesChanged(string value) => SaveIfValid(value, nameof(SafetyNotes), s => s.SafetyNotes = value);

    private void SaveIfValid(object? value, string propertyName, Action<AppSettings> apply)
    {
        if (IsReadyToSave(value, propertyName))
        {
            apply(_settings.Current);
            _settings.Save();
        }
    }

    private void SaveTargetIfValid(int? value, string propertyName, string kind)
    {
        if (!IsReadyToSave(value, propertyName))
        {
            return;
        }

        try
        {
            _targets.Set(kind, value, DateOnly.FromDateTime(DateTime.Today));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not save the {Kind} target", kind);
            _snackbar.Show("Could not save the target. Try again.");
        }
    }

    // Validates here (not only through the binding) so an out-of-range number is never saved.
    private bool IsReadyToSave(object? value, string propertyName)
    {
        if (!_loaded)
        {
            return false;
        }

        ValidateProperty(value, propertyName);
        return !GetErrors(propertyName).Any();
    }
}

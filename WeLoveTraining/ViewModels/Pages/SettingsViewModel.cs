using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using WeLoveTraining.Helpers;
using WeLoveTraining.Models;
using WeLoveTraining.Services;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.ViewModels.Pages;

/// <summary>Targets, safety notes, AI coach, Hevy key, theme and backup. Every change is saved as soon as it is valid.</summary>
public sealed partial class SettingsViewModel : PageViewModelBase
{
    private readonly IThemeService _theme;
    private readonly ISettingsService _settings;
    private readonly ITargetStore _targets;
    private readonly IDatabase _database;
    private readonly IFilePickerService _filePicker;
    private readonly IDialogService _dialogs;
    private readonly ISnackbarService _snackbar;
    private readonly IHevyClient _hevy;
    private readonly ILogger<SettingsViewModel> _logger;
    private readonly bool _loaded;

    public SettingsViewModel(
        IThemeService theme,
        ISettingsService settings,
        ITargetStore targets,
        IDatabase database,
        IFilePickerService filePicker,
        IDialogService dialogs,
        ISnackbarService snackbar,
        IHevyClient hevy,
        ILogger<SettingsViewModel> logger)
    {
        _theme = theme;
        _settings = settings;
        _targets = targets;
        _database = database;
        _filePicker = filePicker;
        _dialogs = dialogs;
        _snackbar = snackbar;
        _hevy = hevy;
        _logger = logger;
        ColorOptions = AppDefaults.Palette.Select(entry => new ColorOption(entry)).ToList();

        foreach (var option in ColorOptions)
        {
            option.IsSelected = option.Color == theme.PrimaryColor;
        }

        var current = settings.Current;
        var today = DateOnly.FromDateTime(DateTime.Today);
        CalorieTarget = DatedTargets.On(targets.History(TargetKind.Calories), today);
        ProteinTarget = DatedTargets.On(targets.History(TargetKind.Protein), today);
        StrengthDaysPerWeek = current.StrengthDaysPerWeek;
        WeekStartDay = current.WeekStartDay;
        ProgramStart = current.ProgramStart?.ToDateTime(TimeOnly.MinValue);
        ProgramWeeks = current.ProgramWeeks;
        SafetyNotes = current.SafetyNotes;
        AiProvider = current.AiProvider;
        AiApiKey = Secrets.Unprotect(current.AiApiKeyProtected);
        HevyApiKey = Secrets.Unprotect(current.HevyApiKeyProtected);
        _loaded = true;
    }

    public override string Title => "Settings";

    // Starts fresh on every visit: every field is re-read from the saved settings each time.
    public override bool KeepAlive => false;

    public IReadOnlyList<ColorOption> ColorOptions { get; }

    public IReadOnlyList<int> StrengthDayOptions { get; } = [1, 2, 3, 4, 5, 6, 7];

    public IReadOnlyList<KeyValuePair<AiProvider, string>> AiProviderOptions { get; } =
    [
        new(AiProvider.CopyPaste, "Copy and paste into the Gemini app"),
        new(AiProvider.GeminiApi, "Gemini API (paid, needs a key)"),
        new(AiProvider.LocalModel, "A model on this computer"),
    ];

    [ObservableProperty]
    [Range(500, 6000, ErrorMessage = "Enter a number from 500 to 6000, or leave it empty.")]
    private int? calorieTarget;

    [ObservableProperty]
    [Range(20, 400, ErrorMessage = "Enter a number from 20 to 400, or leave it empty.")]
    private int? proteinTarget;

    [ObservableProperty]
    private int strengthDaysPerWeek;

    [ObservableProperty]
    private string safetyNotes = string.Empty;

    /// <summary>Every day of the week, Monday first, with its name in her language.</summary>
    public IReadOnlyList<KeyValuePair<DayOfWeek, string>> WeekStartOptions { get; } =
        Enumerable.Range(1, 7).Select(i => (DayOfWeek)(i % 7))
            .Select(d => new KeyValuePair<DayOfWeek, string>(d, System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.GetDayName(d)))
            .ToList();

    [ObservableProperty]
    private DayOfWeek weekStartDay;

    // DatePicker works in DateTime; the setting keeps the date only.
    [ObservableProperty]
    private DateTime? programStart;

    [ObservableProperty]
    private string programWeeks = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAiKeyNeeded))]
    private AiProvider aiProvider;

    [ObservableProperty]
    private string aiApiKey = string.Empty;

    [ObservableProperty]
    private string hevyApiKey = string.Empty;

    /// <summary>What the last Check said about the Hevy key; empty until she checks.</summary>
    [ObservableProperty]
    private string hevyStatus = string.Empty;

    public bool IsAiKeyNeeded => AiProvider == AiProvider.GeminiApi;

    // A change applies from today; earlier days keep the target they had.
    partial void OnCalorieTargetChanged(int? value) => SaveTargetIfValid(value, nameof(CalorieTarget), TargetKind.Calories);

    partial void OnProteinTargetChanged(int? value) => SaveTargetIfValid(value, nameof(ProteinTarget), TargetKind.Protein);

    partial void OnStrengthDaysPerWeekChanged(int value) => SaveIfValid(value, nameof(StrengthDaysPerWeek), s => s.StrengthDaysPerWeek = value);

    partial void OnWeekStartDayChanged(DayOfWeek value) => SaveIfValid(value, nameof(WeekStartDay), s => s.WeekStartDay = value);

    partial void OnProgramStartChanged(DateTime? value) =>
        SaveIfValid(value, nameof(ProgramStart), s => s.ProgramStart = value is { } date ? DateOnly.FromDateTime(date) : null);

    partial void OnProgramWeeksChanged(string value) => SaveIfValid(value, nameof(ProgramWeeks), s => s.ProgramWeeks = value.Trim());

    partial void OnSafetyNotesChanged(string value) => SaveIfValid(value, nameof(SafetyNotes), s => s.SafetyNotes = value);

    partial void OnAiProviderChanged(AiProvider value) => SaveIfValid(value, nameof(AiProvider), s => s.AiProvider = value);

    partial void OnAiApiKeyChanged(string value) => SaveIfValid(value, nameof(AiApiKey), s => s.AiApiKeyProtected = Secrets.Protect(value.Trim()));

    partial void OnHevyApiKeyChanged(string value)
    {
        HevyStatus = string.Empty; // the last result was about the old key
        SaveIfValid(value, nameof(HevyApiKey), s => s.HevyApiKeyProtected = Secrets.Protect(value.Trim()));
    }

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

    [RelayCommand]
    private async Task BackUpAsync()
    {
        var path = _filePicker.PickSaveFile(
            "Back up your data",
            "Backup (*.db)|*.db",
            $"We Love Training backup {DateTime.Now:yyyy-MM-dd}.db",
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
        if (path is null)
        {
            return;
        }

        try
        {
            await Task.Run(() => _database.BackUpTo(path));
            _snackbar.Show("Backup saved.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Backup to {Path} failed", path);
            _snackbar.Show("Could not save the backup. Try another folder.");
        }
    }

    [RelayCommand]
    private async Task RestoreAsync()
    {
        var path = _filePicker.PickFile(
            "Restore a backup",
            "Backup (*.db)|*.db",
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
        if (path is null)
        {
            return;
        }

        var problem = await Task.Run(() => Database.CheckBackup(path));
        if (problem is not null)
        {
            await _dialogs.ShowMessageAsync("Can't restore this file", problem);
            return;
        }

        if (!await _dialogs.ConfirmAsync(
                "Restore this backup?",
                "Your current check-ins and other data are replaced by the backup's. A copy of them is kept as "
                + "training.before-restore.db in the app's data folder. The app restarts when it's done.",
                "Restore"))
        {
            return;
        }

        try
        {
            await Task.Run(() => _database.RestoreFrom(path));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Restore from {Path} failed", path);
            _snackbar.Show("Could not restore the backup. Your data was not changed.");
            return;
        }

        // Pages kept alive still show the old data: start the app again so everything reads the restored file.
        System.Diagnostics.Process.Start(Environment.ProcessPath!);
        System.Windows.Application.Current.Shutdown();
    }

    [RelayCommand]
    private async Task CheckHevyAsync()
    {
        HevyStatus = "Checking…";
        try
        {
            var user = await _hevy.GetUserAsync();
            HevyStatus = user.IsPro
                ? $"Connected. Hevy Pro is active{(user.WeightUnit is { } unit ? $", and you log weights in {unit}" : string.Empty)}."
                : "The key works, but Hevy says Pro isn't active. Syncing workouts needs Hevy Pro.";
        }
        catch (HevyException ex)
        {
            _logger.LogWarning(ex, "Hevy key check failed");
            HevyStatus = ex.Message;
        }
    }

    [RelayCommand]
    private void SelectColor(ColorOption option)
    {
        foreach (var other in ColorOptions)
        {
            other.IsSelected = ReferenceEquals(other, option);
        }

        _theme.SetPalette(option.Entry);
    }
}

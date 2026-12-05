using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using WeLoveTraining.Helpers;
using WeLoveTraining.Models;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.ViewModels.Pages;

/// <summary>Targets, safety notes, AI coach, Hevy key, theme and backup. Every change is saved as soon as it is valid.</summary>
public sealed partial class SettingsViewModel : PageViewModelBase
{
    private readonly IThemeService _theme;
    private readonly ISettingsService _settings;
    private readonly IDatabase _database;
    private readonly IFilePickerService _filePicker;
    private readonly ISnackbarService _snackbar;
    private readonly ILogger<SettingsViewModel> _logger;
    private readonly bool _loaded;

    public SettingsViewModel(
        IThemeService theme,
        ISettingsService settings,
        IDatabase database,
        IFilePickerService filePicker,
        ISnackbarService snackbar,
        ILogger<SettingsViewModel> logger)
    {
        _theme = theme;
        _settings = settings;
        _database = database;
        _filePicker = filePicker;
        _snackbar = snackbar;
        _logger = logger;
        ColorOptions = AppDefaults.Palette.Select(entry => new ColorOption(entry)).ToList();

        foreach (var option in ColorOptions)
        {
            option.IsSelected = option.Color == theme.PrimaryColor;
        }

        var current = settings.Current;
        CalorieTarget = current.CalorieTarget;
        ProteinTarget = current.ProteinTarget;
        StrengthDaysPerWeek = current.StrengthDaysPerWeek;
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

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAiKeyNeeded))]
    private AiProvider aiProvider;

    [ObservableProperty]
    private string aiApiKey = string.Empty;

    [ObservableProperty]
    private string hevyApiKey = string.Empty;

    public bool IsAiKeyNeeded => AiProvider == AiProvider.GeminiApi;

    partial void OnCalorieTargetChanged(int? value) => SaveIfValid(value, nameof(CalorieTarget), s => s.CalorieTarget = value);

    partial void OnProteinTargetChanged(int? value) => SaveIfValid(value, nameof(ProteinTarget), s => s.ProteinTarget = value);

    partial void OnStrengthDaysPerWeekChanged(int value) => SaveIfValid(value, nameof(StrengthDaysPerWeek), s => s.StrengthDaysPerWeek = value);

    partial void OnSafetyNotesChanged(string value) => SaveIfValid(value, nameof(SafetyNotes), s => s.SafetyNotes = value);

    partial void OnAiProviderChanged(AiProvider value) => SaveIfValid(value, nameof(AiProvider), s => s.AiProvider = value);

    partial void OnAiApiKeyChanged(string value) => SaveIfValid(value, nameof(AiApiKey), s => s.AiApiKeyProtected = Secrets.Protect(value.Trim()));

    partial void OnHevyApiKeyChanged(string value) => SaveIfValid(value, nameof(HevyApiKey), s => s.HevyApiKeyProtected = Secrets.Protect(value.Trim()));

    // Validates here (not only through the binding) so an out-of-range number is never saved.
    private void SaveIfValid(object? value, string propertyName, Action<AppSettings> apply)
    {
        if (!_loaded)
        {
            return;
        }

        ValidateProperty(value, propertyName);
        if (GetErrors(propertyName).Any())
        {
            return;
        }

        apply(_settings.Current);
        _settings.Save();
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
    private void SelectColor(ColorOption option)
    {
        foreach (var other in ColorOptions)
        {
            other.IsSelected = ReferenceEquals(other, option);
        }

        _theme.SetPalette(option.Entry);
    }
}

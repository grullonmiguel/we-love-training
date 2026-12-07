using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using WeLoveTraining.Models;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.ViewModels.Pages;

/// <summary>A titled card on the Log page: its number fields side by side, then its notes.</summary>
public sealed record LogGroup(string Name, IReadOnlyList<LogEntryViewModel> Numbers, IReadOnlyList<LogEntryViewModel> Notes)
{
    public string? Icon => Metrics.GroupIcons.GetValueOrDefault(Name);
}

/// <summary>
/// One day's log, today unless she picks an earlier day. Every value stands on its own: she fills in what she has, and
/// each valid change is saved as she types; clearing a field removes that value.
/// </summary>
public sealed partial class LogViewModel : PageViewModelBase
{
    private readonly IMeasurementStore _store;
    private readonly ISnackbarService _snackbar;
    private readonly ILogger<LogViewModel> _logger;

    // Today when the page was last shown, so a page kept alive past midnight moves to the new day.
    private DateTime _shownOn;

    public LogViewModel(IMeasurementStore store, ISnackbarService snackbar, ILogger<LogViewModel> logger)
    {
        _store = store;
        _snackbar = snackbar;
        _logger = logger;
    }

    public override string Title => "Log";

    /// <summary>The last day the date picker offers.</summary>
    public DateTime Today => DateTime.Today;

    // DatePicker works in DateTime; values are stored by date only.
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(NextDayCommand))]
    private DateTime? selectedDate;

    [ObservableProperty]
    private IReadOnlyList<LogGroup> groups = [];

    public override void OnNavigatedTo()
    {
        if (_shownOn != DateTime.Today)
        {
            _shownOn = DateTime.Today;
            OnPropertyChanged(nameof(Today));
            if (SelectedDate != _shownOn)
            {
                SelectedDate = _shownOn; // loads
                return;
            }
        }

        // Reloaded on every visit: a restored backup must not be overwritten from stale fields.
        _ = LoadAsync();
    }

    partial void OnSelectedDateChanged(DateTime? value)
    {
        if (value is not { } day || day > DateTime.Today)
        {
            SelectedDate = DateTime.Today;
            return;
        }

        _ = LoadAsync();
    }

    [RelayCommand]
    private void PreviousDay() => SelectedDate = SelectedDate?.AddDays(-1);

    private bool CanGoForward() => SelectedDate < DateTime.Today;

    [RelayCommand(CanExecute = nameof(CanGoForward))]
    private void NextDay() => SelectedDate = SelectedDate?.AddDays(1);

    private async Task LoadAsync()
    {
        if (SelectedDate is not { } selected)
        {
            return;
        }

        var day = DateOnly.FromDateTime(selected);
        try
        {
            var saved = await Task.Run(() => _store.List(day, day).ToDictionary(m => m.Key, m => m.Value));
            if (SelectedDate != selected)
            {
                return; // she moved on while this day was being read
            }

            // Weight and waist are entered from their cards on Home.
            Groups = Metrics.All.Where(m => m.Key is not (Metrics.BodyWeightKey or Metrics.WaistKey)).GroupBy(m => m.Group).Select(group =>
            {
                var entries = group
                    .Select(m => new LogEntryViewModel(m, saved.GetValueOrDefault(m.Key), (key, value) => Save(key, day, value)))
                    .ToList();
                return new LogGroup(group.Key, entries.Where(e => e.IsNumber).ToList(), entries.Where(e => !e.IsNumber).ToList());
            }).ToList();
        }
        catch (Exception ex)
        {
            Groups = [];
            _logger.LogError(ex, "Could not load the log for {Day}", day);
            _snackbar.Show("Could not load that day. Check the logs if this keeps happening.");
        }
    }

    private void Save(string key, DateOnly day, string? value)
    {
        try
        {
            _store.Save(key, day, value);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not save {Key} for {Day}", key, day);
            _snackbar.Show("Could not save that value. Check the logs if this keeps happening.");
        }
    }
}

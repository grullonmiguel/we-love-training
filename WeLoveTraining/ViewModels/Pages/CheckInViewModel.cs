using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using WeLoveTraining.Helpers;
using WeLoveTraining.Models;
using WeLoveTraining.Services.Interfaces;
using WeLoveTraining.ViewModels.Controls;

namespace WeLoveTraining.ViewModels.Pages;

/// <summary>A titled group of questions on the check-in form (Body, How you felt, ...).</summary>
public sealed record CheckInGroup(string Name, IReadOnlyList<CheckInAnswerViewModel> Answers)
{
    public string? Icon => CheckInQuestions.GroupIcons.GetValueOrDefault(Name);

    /// <summary>No text answers: the numbers and 1 to 5 scales are short enough to sit three to a row.</summary>
    public bool IsGrid => Answers.All(a => a.Question.Kind != AnswerKind.Text);
}

/// <summary>One earlier week in the check-in history, ready to show.</summary>
public sealed record PastCheckIn(DateOnly WeekStart, string WeekLabel, string WeightLabel, string StatusLabel);

/// <summary>
/// This week's check-in form, with the earlier weeks in a side pane that pushes the form aside; opening one shows it in the same form for editing. Every valid answer is saved as she types, so a draft survives closing the app;
/// Submit marks the week as done. Keep-alive (the default), so moving to another page loses nothing either.
/// The page shows at once; the saved answers are read in the background and the cards are added one by one after.
/// </summary>
public sealed partial class CheckInViewModel : PageViewModelBase
{
    private readonly ICheckInStore _store;
    private readonly ISettingsService _settings;
    private readonly ISnackbarService _snackbar;
    private readonly ILogger<CheckInViewModel> _logger;

    // The current week when the form last loaded; a new week starting while the page stays alive reloads it.
    private DateOnly _currentWeekAtLoad;

    public CheckInViewModel(ICheckInStore store, ISettingsService settings, ISnackbarService snackbar, ILogger<CheckInViewModel> logger)
    {
        _store = store;
        _settings = settings;
        _snackbar = snackbar;
        _logger = logger;
    }

    public override string Title => "Check-in";

    /// <summary>The day that starts this check-in's week.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WeekLabel), nameof(IsCurrentWeek))]
    private DateOnly weekStart;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusLabel), nameof(IsSubmitted))]
    private DateTime? submittedAt;

    /// <summary>True once every card is on the page; Submit waits for it.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SubmitCommand), nameof(OpenWeekCommand), nameof(OpenThisWeekCommand))]
    private bool isLoaded;

    public ObservableCollection<CheckInGroup> Groups { get; } = [];

    // Every saved week except the current one, newest first; History shows the ones matching HistoryFilter.
    private IReadOnlyList<PastCheckIn> _past = [];

    /// <summary>The earlier weeks that match <see cref="HistoryFilter"/>, newest first.</summary>
    public ObservableCollection<PastCheckIn> History { get; } = [];

    /// <summary>The side pane listing <see cref="History"/>, opened from the week label in the header.</summary>
    public FlyoutViewModel HistoryPane { get; } = new() { Title = "Past check-ins" };

    /// <summary>Whether the search box in the pane is showing.</summary>
    [ObservableProperty]
    private bool isHistorySearchOpen;

    /// <summary>Keeps the weeks whose date, weight or status contains this text.</summary>
    [ObservableProperty]
    private string historyFilter = string.Empty;

    /// <summary>Shown in the pane when no week is listed; null when some are.</summary>
    public string? HistoryEmptyText => History.Count > 0 ? null
        : _past.Count == 0 ? "No earlier check-ins yet. Each week you fill in is listed here."
        : "No weeks match the search.";

    public string WeekLabel => $"Week of {LongWeek(WeekStart)}";

    public bool IsCurrentWeek => WeekStart == CurrentWeekStart();

    public bool IsSubmitted => SubmittedAt is not null;

    public string StatusLabel => SubmittedAt is { } at ? $"Submitted {at:MMM d, h:mm tt}" : "Draft";

    // First visit, or the page stayed alive into a new week: load this week's form. An earlier week she opened stays open.
    public override void OnNavigatedTo()
    {
        if (CurrentWeekStart() != _currentWeekAtLoad)
        {
            _ = LoadAsync(CurrentWeekStart());
        }
    }

    [RelayCommand(CanExecute = nameof(IsLoaded))]
    private Task OpenWeekAsync(DateOnly week) => LoadAsync(week);

    /// <summary>The magnifying glass: opens the search box, or closes it and clears the search (a hidden filter would only confuse).</summary>
    [RelayCommand]
    private void ToggleHistorySearch()
    {
        IsHistorySearchOpen = !IsHistorySearchOpen;
        if (!IsHistorySearchOpen)
        {
            HistoryFilter = string.Empty;
        }
    }

    partial void OnHistoryFilterChanged(string value) => ApplyHistoryFilter();

    [RelayCommand(CanExecute = nameof(IsLoaded))]
    private Task OpenThisWeekAsync() => LoadAsync(CurrentWeekStart());

    [RelayCommand(CanExecute = nameof(IsLoaded))]
    private void Submit()
    {
        var answers = Groups.SelectMany(g => g.Answers).ToList();
        var unready = answers.Count(a => !a.CheckForSubmit());
        if (unready > 0)
        {
            _snackbar.Show(unready == 1 ? "One question still needs an answer." : $"{unready} questions still need an answer.");
            return;
        }

        try
        {
            _store.Submit(WeekStart);
            SubmittedAt = _store.Get(WeekStart)?.SubmittedAt;
            ShowHistory(_store.List());
            _snackbar.Show("Check-in submitted. Nice work!");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not submit the check-in for {Week}", WeekStart);
            _snackbar.Show("Could not submit the check-in. Your answers are kept; try again.");
        }
    }

    private async Task LoadAsync(DateOnly week)
    {
        IsLoaded = false;
        Groups.Clear();
        _currentWeekAtLoad = CurrentWeekStart();
        WeekStart = week;

        try
        {
            // The first read also loads SQLite and checks the schema: keep it off the UI thread.
            var (saved, history) = await Task.Run(() => (_store.Get(week), _store.List()));
            SubmittedAt = saved?.SubmittedAt;
            ShowHistory(history);

            foreach (var group in CheckInQuestions.All.GroupBy(q => q.Group))
            {
                Groups.Add(new CheckInGroup(
                    group.Key,
                    group.Select(q => new CheckInAnswerViewModel(q, saved?.Answers.GetValueOrDefault(q.Key), SaveAnswer)).ToList()));

                // Let WPF draw (and keep the page animation running) before building the next card.
                await Dispatcher.Yield(DispatcherPriority.Background);
            }

            IsLoaded = true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not load the check-in for {Week}", week);
            _snackbar.Show("Could not load this check-in. Check the logs if this keeps happening.");
        }
    }

    private void ShowHistory(IReadOnlyList<CheckInSummary> saved)
    {
        var current = CurrentWeekStart();
        _past = saved.Where(s => s.WeekStart != current).Select(item =>
        {
            var weight = double.TryParse(item.BodyWeight, NumberStyles.Float, CultureInfo.InvariantCulture, out var lbs)
                ? $"{lbs.ToString("0.#", CultureInfo.CurrentCulture)} lbs"
                : "No weight";
            var status = item.SubmittedAt is { } at ? $"Submitted {at:MMM d}" : "Not submitted";
            return new PastCheckIn(item.WeekStart, $"Week of {LongWeek(item.WeekStart)}", weight, status);
        }).ToList();
        ApplyHistoryFilter();
    }

    private void ApplyHistoryFilter()
    {
        var text = HistoryFilter.Trim();
        History.Clear();
        foreach (var week in _past.Where(w => text.Length == 0
            || $"{w.WeekLabel} {w.WeightLabel} {w.StatusLabel}".Contains(text, StringComparison.CurrentCultureIgnoreCase)))
        {
            History.Add(week);
        }

        var weeks = _past.Count == 1 ? "1 week" : $"{_past.Count} weeks";
        HistoryPane.Subtitle = History.Count == _past.Count ? weeks : $"{History.Count} of {weeks} shown";
        OnPropertyChanged(nameof(HistoryEmptyText));
    }

    // The year only when it is not this year's.
    private static string LongWeek(DateOnly week) =>
        week.ToString(week.Year == DateTime.Today.Year ? "dddd, MMMM d" : "dddd, MMMM d, yyyy", CultureInfo.CurrentCulture);

    private void SaveAnswer(string questionKey, string? value)
    {
        try
        {
            _store.SaveAnswer(WeekStart, questionKey, value);
            if (questionKey == CheckInQuestions.BodyWeightKey)
            {
                // Keep the past check-ins list in step with the weight as she types it.
                ShowHistory(_store.List());
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not save check-in answer {Key}", questionKey);
            _snackbar.Show("Could not save that answer. Check the logs if this keeps happening.");
        }
    }

    private DateOnly CurrentWeekStart() => Weeks.Current(_settings.Current.WeekStartDay);
}

using System.Runtime.InteropServices;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using WeLoveTraining.Helpers;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.ViewModels.Pages;

/// <summary>
/// Copy-and-paste coaching: the weekly summary (<see cref="CoachSummary"/>) to paste into her AI coach. Nothing is sent
/// from the app. Keep-alive (the default), so an AI reply in progress or being read will survive moving to another page;
/// the summary itself is rebuilt on every visit, since the check-in or settings may have changed.
/// </summary>
public sealed partial class CoachViewModel : PageViewModelBase
{
    private readonly ICheckInStore _store;
    private readonly ISettingsService _settings;
    private readonly ITargetStore _targets;
    private readonly IBodyFatStore _bodyFat;
    private readonly ITrainingLog _training;
    private readonly IRoutineStore _routines;
    private readonly IHevyStore _hevy;
    private readonly ISnackbarService _snackbar;
    private readonly ILogger<CoachViewModel> _logger;

    public CoachViewModel(
        ICheckInStore store,
        ISettingsService settings,
        ITargetStore targets,
        IBodyFatStore bodyFat,
        ITrainingLog training,
        IRoutineStore routines,
        IHevyStore hevy,
        ISnackbarService snackbar,
        ILogger<CoachViewModel> logger)
    {
        _store = store;
        _targets = targets;
        _bodyFat = bodyFat;
        _training = training;
        _routines = routines;
        _hevy = hevy;
        _settings = settings;
        _snackbar = snackbar;
        _logger = logger;
    }

    public override string Title => "Coach";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CopyCommand))]
    private string summary = string.Empty;

    /// <summary>Why the summary may be incomplete (nothing answered, or not submitted yet); null when it is complete.</summary>
    [ObservableProperty]
    private string? notice;

    /// <summary>True when the summary has her Hevy workouts, which Hevy's terms say must not train an AI.</summary>
    [ObservableProperty]
    private bool hevyNotice;

    public override void OnNavigatedTo() => _ = LoadAsync();

    // Only real, synced workouts: made-up sample data must never reach the coach.
    private CoachTraining? Training(DateOnly week)
    {
        if (_training.IsSample || _hevy.LastSync() is null)
        {
            return null;
        }

        var period = RoutinePeriods.Shown(_routines.Periods(), week);
        var from = period?.StartsOn is { } start && start <= week ? start : week.AddDays(-49);
        return new CoachTraining(period, _training.Workouts(from, week.AddDays(6)), period is null ? [] : _routines.Routines(period.Id));
    }

    private bool CanCopy() => Summary.Length > 0;

    [RelayCommand(CanExecute = nameof(CanCopy))]
    private void Copy()
    {
        try
        {
            Clipboard.SetText(Summary);
            _snackbar.Show("Summary copied. Paste it into your AI coach.");
        }
        catch (ExternalException ex)
        {
            // Another app can hold the clipboard open for a moment.
            _logger.LogWarning(ex, "Could not copy the coach summary");
            _snackbar.Show("Could not copy the summary. Try again.");
        }
    }

    private async Task LoadAsync()
    {
        var week = Weeks.Current(_settings.Current.WeekStartDay);
        try
        {
            // Both database reads and the text are built off the UI thread, so the page draws at once.
            var settings = _settings.Current;
            var (current, text, hasTraining) = await Task.Run(() =>
            {
                var thisWeek = _store.Get(week);
                // The targets in effect on the week's last day.
                var lastDay = week.AddDays(6);
                var training = Training(week);
                return (thisWeek, CoachSummary.Build(
                    week,
                    thisWeek,
                    _store.Get(week.AddDays(-7)),
                    settings,
                    WeightTrend.Build(_store.List()),
                    DatedTargets.On(_targets.History(TargetKind.Calories), lastDay),
                    DatedTargets.On(_targets.History(TargetKind.Protein), lastDay),
                    _bodyFat.List(),
                    training), training is not null);
            });
            Summary = text;
            HevyNotice = hasTraining;
            Notice = current is null ? "Nothing is answered for this week yet. Fill in the Check-in first."
                : current.SubmittedAt is null ? "This week's check-in is not submitted yet. The summary has the answers so far."
                : null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not build the coach summary for {Week}", week);
            _snackbar.Show("Could not load this week's check-in. Check the logs if this keeps happening.");
        }
    }
}

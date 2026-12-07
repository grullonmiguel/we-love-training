using System.Runtime.InteropServices;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using WeLoveTraining.Helpers;
using WeLoveTraining.Models;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.ViewModels.Pages;

/// <summary>
/// Copy-and-paste coaching: the weekly summary (<see cref="CoachSummary"/>) to paste into her AI coach. Nothing is sent
/// from the app. Keep-alive (the default), so an AI reply in progress or being read will survive moving to another page;
/// the summary itself is rebuilt on every visit, since the log or settings may have changed.
/// </summary>
public sealed partial class CoachViewModel : PageViewModelBase
{
    private readonly IMeasurementStore _store;
    private readonly ISettingsService _settings;
    private readonly ITargetStore _targets;
    private readonly IBodyFatStore _bodyFat;
    private readonly ITrainingLog _training;
    private readonly IRoutineStore _routines;
    private readonly IHevyStore _hevy;
    private readonly ISnackbarService _snackbar;
    private readonly ILogger<CoachViewModel> _logger;

    public CoachViewModel(
        IMeasurementStore store,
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

    /// <summary>Says nothing is logged this week; null once something is.</summary>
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
            var (logged, text, hasTraining) = await Task.Run(() =>
            {
                // Last week too, for the comparison.
                var entries = _store.List(week.AddDays(-7), week.AddDays(6));
                // The targets in effect on the week's last day.
                var lastDay = week.AddDays(6);
                var training = Training(week);
                return (entries.Any(e => e.Day >= week), CoachSummary.Build(
                    week,
                    entries,
                    settings,
                    WeightTrend.Build(_store.History(Metrics.BodyWeightKey), settings.WeekStartDay),
                    DatedTargets.On(_targets.History(TargetKind.Calories), lastDay),
                    DatedTargets.On(_targets.History(TargetKind.Protein), lastDay),
                    _bodyFat.List(),
                    training), training is not null);
            });
            Summary = text;
            HevyNotice = hasTraining;
            Notice = logged ? null : "Nothing is logged for this week yet. Add entries on the Log page.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not build the coach summary for {Week}", week);
            _snackbar.Show("Could not load this week's log. Check the logs if this keeps happening.");
        }
    }
}

using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.Painting.Effects;
using Microsoft.Extensions.Logging;
using SkiaSharp;
using WeLoveTraining.Helpers;
using WeLoveTraining.Services;
using WeLoveTraining.Services.Interfaces;
using WeLoveTraining.ViewModels.Controls;
using WeLoveTraining.ViewModels.Dialogs;

namespace WeLoveTraining.ViewModels.Pages;

/// <summary>One exercise of a routine: its name, its sets in words ("3 × 8–12 reps · rest 1:30"), the coach's notes, the video link found in them and Hevy's picture of it.</summary>
public sealed record RoutineLine(string Title, string Sets, string? Notes, Uri? Video, Uri? Picture);

/// <summary>
/// One routine as saved for a period, with how many workouts were started from it in that period. The next one to do starts
/// open; the others show their title only until she opens them.
/// </summary>
public sealed partial class RoutineCard(string id, string title, string done, bool isNext, IReadOnlyList<RoutineLine> exercises) : ObservableObject
{
    public string Id { get; } = id;

    public string Title { get; } = title;

    public string Done { get; } = done;

    public IReadOnlyList<RoutineLine> Exercises { get; } = exercises;

    [ObservableProperty]
    private bool isNext = isNext;

    [ObservableProperty]
    private bool isExpanded = isNext;
}

/// <summary>A period in the list of periods: its name, dates, and workouts done.</summary>
public sealed record PeriodItem(RoutinePeriod Period, string Name, string Dates, string Workouts);

/// <summary>
/// Strength and consistency over the last 8 weeks: sessions per week against her target, the top weight of the exercise she
/// picks (with each routine period shaded behind it), the gain per exercise from its first to its latest week, weekly
/// volume by muscle group, and a calendar of the days she trained. The workouts come from <see cref="ITrainingLog"/>, which
/// is synced from Hevy (or sample data, which the page says, when <see cref="SampleTrainingLog"/> is registered). Fresh on every visit.
/// </summary>
public sealed partial class TrainingViewModel : PageViewModelBase
{
    private const int WeekCount = 8;

    private readonly ITrainingLog _log;
    private readonly ISettingsService _settings;
    private readonly IThemeService _theme;
    private readonly ISnackbarService _snackbar;
    private readonly IHevySync _sync;
    private readonly IHevyStore _hevy;
    private readonly IRoutineStore _routines;
    private readonly IDialogService _dialogs;
    private readonly ILogger<TrainingViewModel> _logger;
    private IReadOnlyList<Workout> _workouts = [];
    private IReadOnlyList<RoutinePeriod> _periods = [];

    public TrainingViewModel(
        ITrainingLog log,
        ISettingsService settings,
        IThemeService theme,
        ISnackbarService snackbar,
        IHevySync sync,
        IHevyStore hevy,
        IRoutineStore routines,
        IDialogService dialogs,
        ILogger<TrainingViewModel> logger)
    {
        _routines = routines;
        _dialogs = dialogs;
        _log = log;
        _sync = sync;
        _hevy = hevy;
        _settings = settings;
        _theme = theme;
        _snackbar = snackbar;
        _logger = logger;
    }

    public override string Title => "Training";

    // Fresh on every visit so the charts show the latest synced workouts.
    public override bool KeepAlive => false;

    public bool IsSample => _log.IsSample;

    /// <summary>The routine period whose routines are shown: the current one unless she opened another from the list.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPeriod), nameof(IsOtherPeriod))]
    [NotifyCanExecuteChangedFor(nameof(EditPeriodCommand))]
    private RoutinePeriod? shownPeriod;

    public bool HasPeriod => ShownPeriod is not null;

    /// <summary>True when the shown period isn't the one the page opens on, so "Back to the current period" shows.</summary>
    public bool IsOtherPeriod => ShownPeriod is not null && ShownPeriod != RoutinePeriods.Shown(_periods, Today);

    /// <summary>"Program 2 · Nov 2 – Dec 27, 2026".</summary>
    [ObservableProperty]
    private string? periodTitle;

    /// <summary>"Week 4 of 8 · 4 weeks to go · 11 workouts", or how to start when there is no period.</summary>
    [ObservableProperty]
    private string periodStatus = "No routine period yet. Add one with its first day and how many weeks it lasts.";

    [ObservableProperty]
    private ObservableCollection<RoutineCard> routineCards = [];

    /// <summary>Why no routines show, or null when some do.</summary>
    [ObservableProperty]
    private string? routinesEmptyText;

    [ObservableProperty]
    private IReadOnlyList<PeriodItem> periodItems = [];

    /// <summary>Every period, newest first, opened from the Periods button.</summary>
    public FlyoutViewModel PeriodsFlyout { get; } = new() { Title = "Routine periods", Subtitle = "Newest first. Choose one to see its routines." };

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    /// <summary>When Hevy last synced, the sync's progress while it runs, or why it stopped.</summary>
    [ObservableProperty]
    private string? syncStatus;

    [ObservableProperty]
    private ISeries[] sessionsSeries = [];

    [ObservableProperty]
    private string? sessionsSummary;

    [ObservableProperty]
    private Axis[] sessionsXAxes = [new Axis()];

    public Axis[] SessionsYAxes { get; } = [new Axis { MinLimit = 0, MinStep = 1, Labeler = n => $"{n:0}" }];

    /// <summary>Every logged exercise, for the strength chart's picker.</summary>
    [ObservableProperty]
    private IReadOnlyList<string> exercises = [];

    [ObservableProperty]
    private string? selectedExercise;

    [ObservableProperty]
    private ISeries[] strengthSeries = [];

    [ObservableProperty]
    private string? strengthSummary;

    /// <summary>The program's weeks shaded behind the strength line, labeled with their type.</summary>
    [ObservableProperty]
    private RectangularSection[] programSections = [];

    public Axis[] StrengthXAxes { get; } = [new DateTimeAxis(TimeSpan.FromDays(7), date => date.ToString("MMM d", CultureInfo.CurrentCulture))];

    public Axis[] StrengthYAxes { get; } = [new Axis { Labeler = lbs => $"{lbs:0} lbs" }];

    [ObservableProperty]
    private IReadOnlyList<ExerciseGain> gains = [];

    [ObservableProperty]
    private ISeries[] volumeSeries = [];

    [ObservableProperty]
    private string? volumeSummary;

    [ObservableProperty]
    private Axis[] volumeXAxes = [new Axis()];

    public Axis[] VolumeYAxes { get; } = [new Axis { MinLimit = 0, Labeler = lbs => $"{lbs / 1000:0.#}k lbs" }];

    [ObservableProperty]
    private IReadOnlyList<CalendarWeek> calendar = [];

    /// <summary>The calendar's column headings, starting on her first day of the week.</summary>
    [ObservableProperty]
    private IReadOnlyList<string> dayNames = [];

    public override void OnNavigatedTo() => _ = LoadAsync();

    [RelayCommand]
    private async Task SyncAsync()
    {
        // Progress reports arrive late on the UI thread; once the sync is over they would cover its result.
        var finished = false;
        var progress = new Progress<string>(text =>
        {
            if (!finished)
            {
                SyncStatus = text;
            }
        });
        SyncStatus = "Connecting to Hevy…";
        try
        {
            var result = await Task.Run(() => _sync.SyncAsync(progress));
            finished = true;
            var changes = result is { Saved: 0, Deleted: 0 }
                ? "Up to date."
                : $"{Count(result.Saved, "workout")} saved{(result.Deleted > 0 ? $", {Count(result.Deleted, "workout")} removed" : string.Empty)}.";
            SyncStatus = $"{changes} {LastSyncText(_hevy.LastSync())}";
        }
        catch (HevyException ex)
        {
            finished = true;
            _logger.LogWarning(ex, "Hevy sync failed");
            SyncStatus = ex.Message;
            return;
        }
        catch (Exception ex)
        {
            finished = true;
            _logger.LogError(ex, "Hevy sync failed");
            SyncStatus = "The sync stopped. What was already downloaded is saved; sync again to get the rest.";
            return;
        }

        await LoadAsync();
    }

    private static string Count(int n, string noun) => n == 1 ? $"1 {noun}" : $"{n} {noun}s";

    private static string LastSyncText(DateTimeOffset? last) =>
        last is { } time ? $"Last synced {time.ToLocalTime():MMM d, h:mm tt}." : "Not synced with Hevy yet.";

    partial void OnSelectedExerciseChanged(string? value) => ShowStrength();

    private async Task LoadAsync()
    {
        var firstDay = _settings.Current.WeekStartDay;
        var today = DateOnly.FromDateTime(DateTime.Today);
        var weeks = Weeks.Last(WeekCount, today, firstDay);
        try
        {
            DateTimeOffset? lastSync = null;
            _workouts = await Task.Run(() =>
            {
                lastSync = _hevy.LastSync();
                _periods = _routines.Periods();
                return _log.Workouts(weeks[0], weeks[^1].AddDays(6));
            });
            SyncStatus ??= LastSyncText(lastSync);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not load the workouts");
            _snackbar.Show("Could not load your workouts. Check the logs if this keeps happening.");
            return;
        }

        var labels = weeks.Select(w => w.ToString("MMM d", CultureInfo.CurrentCulture)).ToArray();
        var color = ThemeColor();

        var sessions = TrainingStats.SessionsPerWeek(_workouts, weeks, firstDay);
        SessionsSummary = TrainingStats.SessionsSummary(sessions);
        SessionsXAxes = [new Axis { Labels = labels }];
        SessionsSeries =
        [
            new ColumnSeries<int> { Name = "Sessions", Values = sessions.ToArray(), Fill = new SolidColorPaint(color), MaxBarWidth = 36 },
        ];

        var volume = TrainingStats.VolumeByWeek(_workouts, weeks, firstDay);
        VolumeXAxes = [new Axis { Labels = labels }];
        VolumeSeries = volume
            .Select((group, i) => (ISeries)new StackedColumnSeries<double>
            {
                Name = group.Key,
                Values = group.Value,
                Fill = new SolidColorPaint(color.WithAlpha((byte)Math.Max(60, 255 - (i * 45)))),
                MaxBarWidth = 36,
            })
            .ToArray();
        var thisWeekVolume = volume.Values.Sum(v => v[^1]);
        var lastWeekVolume = volume.Values.Sum(v => v[^2]);
        VolumeSummary = $"Last week {WeightTrend.Lbs(Math.Round(lastWeekVolume))} lifted in total (weight × reps), this week so far {WeightTrend.Lbs(Math.Round(thisWeekVolume))}.";

        Gains = TrainingStats.Gains(_workouts, firstDay);
        Calendar = TrainingStats.Calendar(_workouts, weeks, today);
        DayNames = Enumerable.Range(0, 7).Select(i => CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedDayName((DayOfWeek)(((int)firstDay + i) % 7))).ToList();

        // The same 8 weeks as the other charts, whatever the program's length.
        StrengthXAxes[0].MinLimit = weeks[0].ToDateTime(TimeOnly.MinValue).Ticks;
        StrengthXAxes[0].MaxLimit = weeks[^1].AddDays(7).ToDateTime(TimeOnly.MinValue).Ticks;
        ProgramSections = ProgramBands(color);
        Exercises = TrainingStats.Exercises(_workouts);
        SelectedExercise = Exercises.FirstOrDefault();
        await ShowPeriodAsync(RoutinePeriods.Shown(_periods, today));
    }

    [RelayCommand]
    private async Task NewPeriodAsync()
    {
        // A new period usually starts when the current one ends.
        var current = RoutinePeriods.Current(_periods, Today);
        var start = current is { EndsOn: var end } && end != DateOnly.MaxValue ? end.AddDays(1) : Today;
        await SavePeriodAsync(new RoutinePeriodDialogViewModel(null, start));
    }

    private bool CanEditPeriod() => ShownPeriod is not null;

    [RelayCommand(CanExecute = nameof(CanEditPeriod))]
    private Task EditPeriodAsync() => SavePeriodAsync(new RoutinePeriodDialogViewModel(ShownPeriod, Today));

    [RelayCommand]
    private async Task OpenPeriodAsync(PeriodItem item)
    {
        PeriodsFlyout.Close();
        await ShowPeriodAsync(item.Period);
    }

    [RelayCommand]
    private Task BackToCurrentPeriodAsync() => ShowPeriodAsync(RoutinePeriods.Shown(_periods, Today));

    private async Task SavePeriodAsync(RoutinePeriodDialogViewModel dialog)
    {
        if (await _dialogs.ShowAsync(dialog) is not { } period)
        {
            return;
        }

        try
        {
            await Task.Run(() => _routines.Save(period));
        }
        catch (InvalidOperationException ex)
        {
            await _dialogs.ShowMessageAsync("Can't save this period", ex.Message);
            return;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not save the routine period");
            _snackbar.Show("Could not save the period. Try again.");
            return;
        }

        // The bands on the strength chart and the period list change too.
        await LoadAsync();
    }

    private async Task ShowPeriodAsync(RoutinePeriod? period)
    {
        ShownPeriod = period;
        if (period is null)
        {
            PeriodTitle = null;
            RoutineCards = [];
            RoutinesEmptyText = null;
            PeriodItems = [];
            return;
        }

        var today = Today;
        try
        {
            var (routines, sessions, items, pictures, lastRoutine) = await Task.Run(() =>
            {
                // Workouts up to today: a period still running isn't short of the weeks still to come.
                var done = _periods.ToDictionary(p => p.Id, p => p.StartsOn > today ? 0 : _routines.SessionsByRoutine(p.StartsOn, Min(p.EndsOn, today)).Values.Sum());
                var thumbnails = _hevy.ExerciseTemplates().ToDictionary(t => t.Id, t => t.ThumbnailUrl);
                return (_routines.Routines(period.Id), _routines.SessionsByRoutine(period.StartsOn, Min(period.EndsOn, today)), done, thumbnails, _routines.LastRoutineId());
            });

            // "Next" only for the period she is following now (or about to start), not for one looked back at.
            _lastRoutineId = RoutinePeriods.ForRoutines(_periods, today)?.Id == period.Id ? lastRoutine ?? string.Empty : null;
            var next = _lastRoutineId is null ? null : RoutinePeriods.Next(routines.Select(r => r.Id).ToList(), _lastRoutineId);

            string Workouts(RoutinePeriod p) => items[p.Id] == 1 ? "1 workout" : $"{items[p.Id]} workouts";

            PeriodTitle = $"{period.Name} · {RoutinePeriods.Dates(period)}";
            var status = Weeks.ProgramStatus(period.StartsOn, period.Weeks, today);
            PeriodStatus = string.Join(" · ", new[] { status, period.StartsOn > today ? null : Workouts(period) }.Where(s => s is not null));
            RoutineCards = new(routines
                .Select(r => new RoutineCard(
                    r.Id,
                    r.Title,
                    sessions.GetValueOrDefault(r.Id) switch { 0 => "Not done yet", 1 => "Done once", var n => $"Done {n} times" },
                    r.Id == next,
                    r.Exercises.Select(e =>
                    {
                        var (notes, video) = NoteLinks.Split(e.Notes);
                        return new RoutineLine(e.Title, RoutinePeriods.Sets(e), notes, video, Picture(pictures.GetValueOrDefault(e.ExerciseTemplateId)));
                    }).ToList())));
            RoutinesEmptyText = routines.Count > 0 ? null
                : period.Contains(today) ? "No routines saved for this period yet. Sync with Hevy to save the routines you follow now."
                : "No routines were saved for this period.";
            PeriodItems = _periods.Reverse().Select(p => new PeriodItem(p, p.Name, RoutinePeriods.Dates(p), p.StartsOn > today ? "Not started" : Workouts(p))).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not load the routines of period {Id}", period.Id);
            _snackbar.Show("Could not load the routines. Check the logs if this keeps happening.");
        }
    }

    private static DateOnly Min(DateOnly a, DateOnly b) => a < b ? a : b;

    // The routine of her latest workout ("" for none) while the shown period is the one she follows; null otherwise.
    private string? _lastRoutineId;

    [RelayCommand]
    private Task MoveRoutineUpAsync(RoutineCard card) => MoveRoutineAsync(card, -1);

    [RelayCommand]
    private Task MoveRoutineDownAsync(RoutineCard card) => MoveRoutineAsync(card, 1);

    // Moves the card in place, so every card stays open or closed as she left it.
    private async Task MoveRoutineAsync(RoutineCard card, int offset)
    {
        var from = RoutineCards.IndexOf(card);
        var to = from + offset;
        if (ShownPeriod is not { } period || from < 0 || to < 0 || to >= RoutineCards.Count)
        {
            return;
        }

        try
        {
            await Task.Run(() => _routines.MoveRoutine(period.Id, card.Id, offset));
            RoutineCards.Move(from, to);
            var next = _lastRoutineId is null ? null : RoutinePeriods.Next(RoutineCards.Select(c => c.Id).ToList(), _lastRoutineId);
            foreach (var each in RoutineCards)
            {
                each.IsNext = each.Id == next;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not move routine {Id}", card.Id);
            _snackbar.Show("Could not move the routine. Try again.");
        }
    }

    // Only https, so the data can't point the app at a file or a network share.
    // shortcut: loaded from Hevy each time, so no pictures offline; keep copies in the data folder if that matters.
    private static Uri? Picture(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var link) && link.Scheme == Uri.UriSchemeHttps ? link : null;

    // In her browser. The link is always http or https (see NoteLinks).
    [RelayCommand]
    private void WatchVideo(Uri link)
    {
        try
        {
            Process.Start(new ProcessStartInfo(link.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not open the video link {Link}", link);
            _snackbar.Show("Could not open the video link.");
        }
    }

    private void ShowStrength()
    {
        if (SelectedExercise is not { } exercise)
        {
            StrengthSeries = [];
            StrengthSummary = null;
            return;
        }

        var tops = TrainingStats.TopWeights(_workouts, exercise, _settings.Current.WeekStartDay);
        var color = ThemeColor();
        StrengthSeries =
        [
            new LineSeries<ObservablePoint>
            {
                Name = exercise,
                Values = tops.Select(t => new ObservablePoint(t.Week.ToDateTime(TimeOnly.MinValue).Ticks, t.Lbs)).ToList(),
                Stroke = new SolidColorPaint(color, 3),
                Fill = null,
                GeometrySize = 9,
                GeometryStroke = new SolidColorPaint(color, 3),
                GeometryFill = new SolidColorPaint(SKColors.White),
                LineSmoothness = 0,
            },
        ];
        StrengthSummary = tops.Count switch
        {
            0 => $"No {exercise} in the last {WeekCount} weeks.",
            1 => $"{exercise}: top set {WeightTrend.Lbs(tops[0].Lbs)} in the week of {tops[0].Week:MMM d}.",
            _ => $"{exercise}: top set {WeightTrend.Lbs(tops[^1].Lbs)} in the week of {tops[^1].Week:MMM d}, "
                + $"from {WeightTrend.Lbs(tops[0].Lbs)} in the week of {tops[0].Week:MMM d}.",
        };
    }

    // One band per routine period, its name written at the top; neighbours alternate shades. An open-ended one runs to today.
    private RectangularSection[] ProgramBands(SKColor color)
    {
        return _periods
            .Select((p, i) => new RectangularSection
            {
                Xi = p.StartsOn.ToDateTime(TimeOnly.MinValue).Ticks,
                Xj = (p.EndsOn == DateOnly.MaxValue ? Today : p.EndsOn).AddDays(1).ToDateTime(TimeOnly.MinValue).Ticks,
                Fill = new SolidColorPaint(color.WithAlpha((byte)(12 + (i % 2 * 14)))),
                Label = p.Name,
                LabelSize = 12,
                LabelPaint = new SolidColorPaint(color.WithAlpha(200)),
            })
            .ToArray();
    }


    // shortcut: the charts take the theme color when the page loads; the page is rebuilt on every visit, so a new theme shows next time.
    private SKColor ThemeColor() => new(_theme.PrimaryColor.R, _theme.PrimaryColor.G, _theme.PrimaryColor.B);
}

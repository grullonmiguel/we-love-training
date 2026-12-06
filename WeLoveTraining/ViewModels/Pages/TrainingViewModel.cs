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

namespace WeLoveTraining.ViewModels.Pages;

/// <summary>
/// Strength and consistency over the last 8 weeks: sessions per week against her target, the top weight of the exercise she
/// picks (with the program's week types shaded behind it), the gain per exercise from its first to its latest week, weekly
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
    private readonly ILogger<TrainingViewModel> _logger;
    private IReadOnlyList<Workout> _workouts = [];

    public TrainingViewModel(
        ITrainingLog log,
        ISettingsService settings,
        IThemeService theme,
        ISnackbarService snackbar,
        IHevySync sync,
        IHevyStore hevy,
        ILogger<TrainingViewModel> logger)
    {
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

        var target = _settings.Current.StrengthDaysPerWeek;
        var sessions = TrainingStats.SessionsPerWeek(_workouts, weeks, firstDay);
        SessionsSummary = TrainingStats.SessionsSummary(sessions, target);
        SessionsXAxes = [new Axis { Labels = labels }];
        SessionsSeries =
        [
            new ColumnSeries<int> { Name = "Sessions", Values = sessions.ToArray(), Fill = new SolidColorPaint(color), MaxBarWidth = 36 },
            TargetLine(Enumerable.Repeat((double?)target, weeks.Count), $"Target ({target})", color),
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

    // One band per program week, its type written at the top; the same type gets the same shade.
    private RectangularSection[] ProgramBands(SKColor color)
    {
        var schedule = Weeks.ProgramSchedule(_settings.Current.ProgramStart, _settings.Current.ProgramWeeks);
        var types = schedule.Select(s => s.Type).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return schedule
            .Select(s => new RectangularSection
            {
                Xi = s.Start.ToDateTime(TimeOnly.MinValue).Ticks,
                Xj = s.Start.AddDays(7).ToDateTime(TimeOnly.MinValue).Ticks,
                Fill = new SolidColorPaint(color.WithAlpha((byte)(12 + (types.FindIndex(t => string.Equals(t, s.Type, StringComparison.OrdinalIgnoreCase)) % 3 * 14)))),
                Label = s.Type,
                LabelSize = 12,
                LabelPaint = new SolidColorPaint(color.WithAlpha(200)),
            })
            .ToArray();
    }

    private static LineSeries<double?> TargetLine(IEnumerable<double?> values, string name, SKColor color) => new()
    {
        Name = name,
        Values = values.ToArray(),
        Stroke = new SolidColorPaint(color.WithAlpha(160), 2) { PathEffect = new DashEffect([6, 4]) },
        Fill = null,
        GeometrySize = 0,
        LineSmoothness = 0,
        IsHoverable = false,
    };

    // shortcut: the charts take the theme color when the page loads; the page is rebuilt on every visit, so a new theme shows next time.
    private SKColor ThemeColor() => new(_theme.PrimaryColor.R, _theme.PrimaryColor.G, _theme.PrimaryColor.B);
}

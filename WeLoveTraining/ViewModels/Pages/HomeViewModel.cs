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
using WeLoveTraining.Models;
using WeLoveTraining.Services.Interfaces;
using WeLoveTraining.ViewModels.Controls;
using WeLoveTraining.ViewModels.Dialogs;

namespace WeLoveTraining.ViewModels.Pages;

/// <summary>
/// Her week at a glance and her progress: this week's check-in, body weight and energy, then the weight trend chart, the
/// waist, hips and body fat charts and the grid of 1 to 5 answers over the last 8 weeks. Body fat is measured now and then, not
/// weekly, so it is added here (and listed in a flyout, where a mistake can be deleted) rather than in the check-in.
/// The Training tile counts this week's sessions; the Nutrition tile waits for Cronometer. Fresh on every visit, so the numbers include the latest
/// check-in; the page shows at once and the numbers fill in from the background.
/// </summary>
public sealed partial class HomeViewModel : PageViewModelBase
{
    private const int TrendWeeks = 8;

    private readonly ICheckInStore _store;
    private readonly IBodyFatStore _bodyFat;
    private readonly ITrainingLog _training;
    private readonly IHevyStore _hevy;
    private readonly IRoutineStore _routines;
    private readonly IDialogService _dialogs;
    private readonly INavigationService _navigation;
    private readonly IThemeService _theme;
    private readonly ISettingsService _settings;
    private readonly ISnackbarService _snackbar;
    private readonly ILogger<HomeViewModel> _logger;

    public HomeViewModel(
        ICheckInStore store,
        IBodyFatStore bodyFat,
        ITrainingLog training,
        IHevyStore hevy,
        IRoutineStore routines,
        IDialogService dialogs,
        INavigationService navigation,
        IThemeService theme,
        ISettingsService settings,
        ISnackbarService snackbar,
        ILogger<HomeViewModel> logger)
    {
        _store = store;
        _bodyFat = bodyFat;
        _training = training;
        _hevy = hevy;
        _routines = routines;
        _dialogs = dialogs;
        _navigation = navigation;
        _theme = theme;
        _settings = settings;
        _snackbar = snackbar;
        _logger = logger;
    }

    public override string Title => "Home";

    // Fresh on every visit so the week's numbers include the latest check-in, sync and import.
    public override bool KeepAlive => false;

    public string WeekLabel => $"Week of {Weeks.Current(_settings.Current.WeekStartDay):dddd, MMMM d}";

    /// <summary>"Program 2 · Week 4 of 8 · CHOQUE" from the routine period shown on Training, or null when there is none.</summary>
    [ObservableProperty]
    private string? programStatus;

    [ObservableProperty]
    private string checkInStatus = string.Empty;

    /// <summary>"2 of 3": this week's sessions against her strength-day target.</summary>
    [ObservableProperty]
    private string trainingSessions = string.Empty;

    [ObservableProperty]
    private string trainingNote = string.Empty;

    [ObservableProperty]
    private string weight = "No weight yet";

    [ObservableProperty]
    private string weightChange = "Enter your body weight in the check-in.";

    /// <summary>Body weight and its 4-week average, one point per week with a weight.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWeightTrend))]
    private ISeries[] weightSeries = [];

    /// <summary>The chart in one line (also what a screen reader hears); null until a week has a weight.</summary>
    [ObservableProperty]
    private string? weightSummary;

    /// <summary>A line needs two weeks with a weight.</summary>
    public bool HasWeightTrend => WeightSeries.Length > 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWaist))]
    private ISeries[] waistSeries = [];

    public bool HasWaist => WaistSeries.Length > 0;

    [ObservableProperty]
    private string? waistSummary;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasHips))]
    private ISeries[] hipsSeries = [];

    public bool HasHips => HipsSeries.Length > 0;

    [ObservableProperty]
    private string? hipsSummary;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasBodyFat))]
    private ISeries[] bodyFatSeries = [];

    public bool HasBodyFat => BodyFatSeries.Length > 0;

    [ObservableProperty]
    private string? bodyFatSummary;

    /// <summary>Every body fat measurement, newest first, for the flyout.</summary>
    [ObservableProperty]
    private IReadOnlyList<BodyFatEntry> bodyFatEntries = [];

    public FlyoutViewModel BodyFatFlyout { get; } = new() { Title = "Body fat", Subtitle = "Every measurement, newest first" };

    [ObservableProperty]
    private string energy = "No answer yet";

    [ObservableProperty]
    private string energyNote = "Rate your energy in the check-in.";

    [ObservableProperty]
    private ISeries[] energySeries = [];

    /// <summary>The grid's column headings, oldest week first ("Oct 5").</summary>
    [ObservableProperty]
    private IReadOnlyList<string> scoreWeeks = [];

    /// <summary>A row per 1 to 5 question, a square per week.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasScores))]
    private IReadOnlyList<ScoreRow> scoreRows = [];

    public bool HasScores => ScoreWeeks.Count > 0;

    // Each chart axis needs its own Axis object; LiveCharts can't share one between charts or between X and Y.
    public Axis[] WeightXAxes { get; } = [new DateTimeAxis(TimeSpan.FromDays(7), date => date.ToString("MMM d", CultureInfo.CurrentCulture))];

    public Axis[] WeightYAxes { get; } = [new Axis { Labeler = lbs => $"{lbs:0} lbs" }];

    public Axis[] WaistXAxes { get; } = [new DateTimeAxis(TimeSpan.FromDays(7), date => date.ToString("MMM d", CultureInfo.CurrentCulture))];

    public Axis[] WaistYAxes { get; } = [new Axis { Labeler = inches => $"{inches:0.#} in" }];

    public Axis[] HipsXAxes { get; } = [new DateTimeAxis(TimeSpan.FromDays(7), date => date.ToString("MMM d", CultureInfo.CurrentCulture))];

    public Axis[] HipsYAxes { get; } = [new Axis { Labeler = inches => $"{inches:0.#} in" }];

    // Measured now and then over the year, so the axis is by month rather than by week.
    public Axis[] BodyFatXAxes { get; } = [new DateTimeAxis(TimeSpan.FromDays(30), date => date.ToString("MMM yyyy", CultureInfo.CurrentCulture))];

    public Axis[] BodyFatYAxes { get; } = [new Axis { Labeler = percent => $"{percent:0.#}%" }];

    // The energy line shows only the shape: no axes, labels or tooltips.
    public Axis[] EnergyXAxes { get; } = [new Axis { IsVisible = false }];

    // Energy keeps the whole 1 to 5 range, so a one-point change doesn't look like a cliff.
    public Axis[] EnergyYAxes { get; } = [new Axis { IsVisible = false, MinLimit = 1, MaxLimit = 5 }];

    public override void OnNavigatedTo()
    {
        _ = LoadAsync();
        _ = LoadBodyFatAsync();
    }

    [RelayCommand]
    private void OpenCheckIn() => _navigation.NavigateTo<CheckInViewModel>();

    [RelayCommand]
    private async Task AddBodyFatAsync()
    {
        if (await _dialogs.ShowAsync(new BodyFatDialogViewModel()) is not { } entry)
        {
            return;
        }

        try
        {
            await Task.Run(() => _bodyFat.Save(entry));
            _snackbar.Show($"Body fat {BodyFat.Percent(entry.Percent)} saved for {BodyFat.Day(entry.MeasuredOn)}.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not save a body fat measurement");
            _snackbar.Show("Could not save the measurement. Try again.");
        }

        await LoadBodyFatAsync();
    }

    [RelayCommand]
    private async Task DeleteBodyFatAsync(BodyFatEntry entry)
    {
        if (!await _dialogs.ConfirmAsync(
                "Delete this measurement?",
                $"Body fat {BodyFat.Percent(entry.Percent)} on {BodyFat.Day(entry.MeasuredOn)} is removed. This can't be undone.",
                "Delete"))
        {
            return;
        }

        try
        {
            await Task.Run(() => _bodyFat.Delete(entry.MeasuredOn));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not delete the body fat measurement of {Day}", entry.MeasuredOn);
            _snackbar.Show("Could not delete the measurement. Try again.");
        }

        await LoadBodyFatAsync();
    }

    private async Task LoadBodyFatAsync()
    {
        try
        {
            var entries = await Task.Run(_bodyFat.List);
            BodyFatSummary = BodyFat.Summary(entries);
            BodyFatEntries = entries.Reverse().ToList();
            BodyFatSeries = entries.Count < 2 ? [] : Line(entries.Select(e => At(e.MeasuredOn, e.Percent)), "Body fat");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not load the body fat measurements");
            _snackbar.Show("Could not load your body fat measurements.");
        }
    }

    private async Task LoadAsync()
    {
        var week = Weeks.Current(_settings.Current.WeekStartDay);
        try
        {
            var firstDay = _settings.Current.WeekStartDay;
            var (thisWeek, weights, waist, hips, scales, workouts, lastSync, periods) = await Task.Run(() =>
                (_store.Get(week),
                 WeightTrend.Build(_store.List()),
                 WeightTrend.Build(_store.AnswerHistory("waist")),
                 WeightTrend.Build(_store.AnswerHistory("hips")),
                 CheckInQuestions.All
                     .Where(q => q.Kind == AnswerKind.Scale)
                     .ToDictionary(q => q.Key, q => _store.AnswerHistory(q.Key)),
                 _training.Workouts(week, week.AddDays(6)),
                 _hevy.LastSync(),
                 _routines.Periods()));
            var energy = HomeSummary.RecentScores(scales["energy"], TrendWeeks);
            var (scoreWeeks, scoreRows) = ScoreGrid.Build(scales, TrendWeeks);
            ScoreWeeks = scoreWeeks.Select(w => w.ToString("MMM d", CultureInfo.CurrentCulture)).ToList();
            ScoreRows = scoreRows;

            CheckInStatus = HomeSummary.CheckInStatus(thisWeek);
            var today = DateOnly.FromDateTime(DateTime.Today);
            ProgramStatus = RoutinePeriods.Shown(periods, today) is { } period && Weeks.ProgramStatus(period.StartsOn, period.WeekTypes, today) is { } status
                ? $"{period.Name} · {status}"
                : null;

            var target = _settings.Current.StrengthDaysPerWeek;
            var sessions = TrainingStats.SessionsPerWeek(workouts, [week], firstDay)[0];
            TrainingSessions = $"{sessions} of {target}";
            TrainingNote = HomeSummary.TrainingNote(sessions, target, _training.IsSample, lastSync);

            if (weights.Count > 0)
            {
                Weight = WeightTrend.Lbs(weights[^1].Lbs);
                WeightChange = weights.Count > 1 ? WeightTrend.ChangeSince(weights[^2], weights[^1]) : "Your first weigh-in.";
            }

            ShowWeightTrend(weights);
            (WaistSummary, WaistSeries) = (WeightTrend.Summary(waist, "in"), Measurement(waist, "Waist"));
            (HipsSummary, HipsSeries) = (WeightTrend.Summary(hips, "in"), Measurement(hips, "Hips"));

            if (energy.Count > 0)
            {
                Energy = $"{energy[^1].Score} of 5";
                EnergyNote = $"Week of {energy[^1].Week:MMM d}" + (energy.Count > 1 ? $", average {energy.Average(e => e.Score):0.#} over {energy.Count} weeks" : string.Empty);
                EnergySeries = Sparkline(energy.Select(e => At(e.Week, e.Score)));
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not load the Home page");
            _snackbar.Show("Could not load your week. Check the logs if this keeps happening.");
        }
    }

    // shortcut: the lines take the theme color when the page loads; Home is rebuilt on every visit, so a new theme shows next time.
    private SKColor ThemeColor() => new(_theme.PrimaryColor.R, _theme.PrimaryColor.G, _theme.PrimaryColor.B);

    private void ShowWeightTrend(IReadOnlyList<WeightPoint> points)
    {
        WeightSummary = WeightTrend.Summary(points);
        if (points.Count < 2)
        {
            WeightSeries = [];
            return;
        }

        var color = ThemeColor();
        WeightSeries =
        [
            new LineSeries<ObservablePoint>
            {
                Name = "Weight",
                Values = points.Select(p => At(p.Week, p.Lbs)).ToList(),
                Stroke = new SolidColorPaint(color, 3),
                Fill = null,
                GeometrySize = 9,
                GeometryStroke = new SolidColorPaint(color, 3),
                GeometryFill = new SolidColorPaint(SKColors.White),
                LineSmoothness = 0,
            },
            new LineSeries<ObservablePoint>
            {
                Name = "4-week average",
                Values = points.Select(p => At(p.Week, p.Average)).ToList(),
                Stroke = new SolidColorPaint(color.WithAlpha(140), 2) { PathEffect = new DashEffect([6, 4]) },
                Fill = null,
                GeometrySize = 0,
                LineSmoothness = 0,
            },
        ];
    }

    // One line per measurement, without the average line, so the small charts stay easy to read.
    private ISeries[] Measurement(IReadOnlyList<WeightPoint> points, string name) =>
        points.Count < 2 ? [] : Line(points.Select(p => At(p.Week, p.Lbs)), name);

    private ISeries[] Line(IEnumerable<ObservablePoint> values, string name)
    {
        var color = ThemeColor();
        return
        [
            new LineSeries<ObservablePoint>
            {
                Name = name,
                Values = values.ToList(),
                Stroke = new SolidColorPaint(color, 3),
                Fill = null,
                GeometrySize = 7,
                GeometryStroke = new SolidColorPaint(color, 3),
                GeometryFill = new SolidColorPaint(SKColors.White),
                LineSmoothness = 0,
            },
        ];
    }

    private static ObservablePoint At(DateOnly week, double value) => new(week.ToDateTime(TimeOnly.MinValue).Ticks, value);

    private ISeries[] Sparkline(IEnumerable<ObservablePoint> points)
    {
        var values = points.ToList();
        if (values.Count < 2)
        {
            return [];
        }

        var color = ThemeColor();
        return
        [
            new LineSeries<ObservablePoint>
            {
                Values = values,
                Stroke = new SolidColorPaint(color, 2.5f),
                Fill = new SolidColorPaint(color.WithAlpha(28)),
                GeometrySize = 0,
                LineSmoothness = 0.3,
                IsHoverable = false,
            },
        ];
    }
}

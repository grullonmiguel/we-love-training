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

namespace WeLoveTraining.ViewModels.Pages;

/// <summary>
/// Her week at a glance and her progress: this week's check-in, body weight and energy, then the weight trend chart, the
/// waist and hips charts and the grid of 1 to 5 answers over the last 8 weeks.
/// Training and Nutrition tiles wait for Hevy and Cronometer. Fresh on every visit, so the numbers include the latest
/// check-in; the page shows at once and the numbers fill in from the background.
/// </summary>
public sealed partial class HomeViewModel : PageViewModelBase
{
    private const int TrendWeeks = 8;

    private readonly ICheckInStore _store;
    private readonly INavigationService _navigation;
    private readonly IThemeService _theme;
    private readonly ISettingsService _settings;
    private readonly ISnackbarService _snackbar;
    private readonly ILogger<HomeViewModel> _logger;

    public HomeViewModel(
        ICheckInStore store,
        INavigationService navigation,
        IThemeService theme,
        ISettingsService settings,
        ISnackbarService snackbar,
        ILogger<HomeViewModel> logger)
    {
        _store = store;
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

    /// <summary>"Week 4 of 8 · CHOQUE", or null when no program is set in Settings.</summary>
    public string? ProgramStatus => Weeks.ProgramStatus(_settings.Current.ProgramStart, _settings.Current.ProgramWeeks, DateOnly.FromDateTime(DateTime.Today));

    [ObservableProperty]
    private string checkInStatus = string.Empty;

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

    // The energy line shows only the shape: no axes, labels or tooltips.
    public Axis[] EnergyXAxes { get; } = [new Axis { IsVisible = false }];

    // Energy keeps the whole 1 to 5 range, so a one-point change doesn't look like a cliff.
    public Axis[] EnergyYAxes { get; } = [new Axis { IsVisible = false, MinLimit = 1, MaxLimit = 5 }];

    public override void OnNavigatedTo() => _ = LoadAsync();

    [RelayCommand]
    private void OpenCheckIn() => _navigation.NavigateTo<CheckInViewModel>();

    private async Task LoadAsync()
    {
        var week = Weeks.Current(_settings.Current.WeekStartDay);
        try
        {
            var (thisWeek, weights, waist, hips, scales) = await Task.Run(() =>
                (_store.Get(week),
                 WeightTrend.Build(_store.List()),
                 WeightTrend.Build(_store.AnswerHistory("waist")),
                 WeightTrend.Build(_store.AnswerHistory("hips")),
                 CheckInQuestions.All
                     .Where(q => q.Kind == AnswerKind.Scale)
                     .ToDictionary(q => q.Key, q => _store.AnswerHistory(q.Key))));
            var energy = HomeSummary.RecentScores(scales["energy"], TrendWeeks);
            var (scoreWeeks, scoreRows) = ScoreGrid.Build(scales, TrendWeeks);
            ScoreWeeks = scoreWeeks.Select(w => w.ToString("MMM d", CultureInfo.CurrentCulture)).ToList();
            ScoreRows = scoreRows;

            CheckInStatus = HomeSummary.CheckInStatus(thisWeek);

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
    private ISeries[] Measurement(IReadOnlyList<WeightPoint> points, string name)
    {
        if (points.Count < 2)
        {
            return [];
        }

        var color = ThemeColor();
        return
        [
            new LineSeries<ObservablePoint>
            {
                Name = name,
                Values = points.Select(p => At(p.Week, p.Lbs)).ToList(),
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

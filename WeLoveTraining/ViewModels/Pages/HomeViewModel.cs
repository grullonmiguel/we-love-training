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
/// Her week at a glance and her progress: body weight and body fat, then one Trends card with a tab each for weight, body
/// fat, waist and hips (hips only once one is logged). Weight, waist and body fat are added here by clicking their cards; hips
/// is logged on the Log page. Weight, waist and hips are shown as weekly averages; body fat is listed in a flyout, where a mistake can be deleted.
/// The Training tile counts this week's sessions; the Nutrition tile waits for Cronometer. Fresh on every visit, so the numbers include the latest
/// entries; the page shows at once and the numbers fill in from the background.
/// </summary>
public sealed partial class HomeViewModel : PageViewModelBase
{
    private const string NoBodyFatHint = "Click to add a measurement.";

    private readonly IMeasurementStore _store;
    private readonly IBodyFatStore _bodyFat;
    private readonly ITrainingLog _training;
    private readonly IHevyStore _hevy;
    private readonly IRoutineStore _routines;
    private readonly IDialogService _dialogs;
    private readonly IThemeService _theme;
    private readonly ISettingsService _settings;
    private readonly ISnackbarService _snackbar;
    private readonly ILogger<HomeViewModel> _logger;

    public HomeViewModel(
        IMeasurementStore store,
        IBodyFatStore bodyFat,
        ITrainingLog training,
        IHevyStore hevy,
        IRoutineStore routines,
        IDialogService dialogs,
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
        _theme = theme;
        _settings = settings;
        _snackbar = snackbar;
        _logger = logger;
    }

    public override string Title => "Home";

    // Fresh on every visit so the week's numbers include the latest log, sync and import.
    public override bool KeepAlive => false;

    /// <summary>"Welcome back, Gigi!", or "Welcome back!" without a name in Profile.</summary>
    public string Greeting => string.IsNullOrWhiteSpace(_settings.Current.UserName) ? "Welcome back!" : $"Welcome back, {_settings.Current.UserName}!";

    public string WeekLabel => $"Week of {Weeks.Current(_settings.Current.WeekStartDay):dddd, MMMM d}";

    /// <summary>"Program 2 · Week 4 of 8 · 4 weeks to go" from the routine period shown on Training, or null when there is none.</summary>
    [ObservableProperty]
    private string? programStatus;

    /// <summary>"2 this week": sessions logged in Hevy this week.</summary>
    [ObservableProperty]
    private string trainingSessions = string.Empty;

    [ObservableProperty]
    private string trainingNote = string.Empty;

    [ObservableProperty]
    private string weight = "No weight yet";

    /// <summary>Since the week before; null until there are two weigh-ins.</summary>
    [ObservableProperty]
    private ChangeNote? weightChange;

    [ObservableProperty]
    private string weightHint = "Click to add a weigh-in.";

    [ObservableProperty]
    private string waist = "No waist yet";

    [ObservableProperty]
    private ChangeNote? waistChange;

    [ObservableProperty]
    private string waistHint = "Click to add a measurement.";

    /// <summary>The Hips tab stays hidden until there is a value to show.</summary>
    [ObservableProperty]
    private bool hasHips;

    [ObservableProperty]
    private string bodyFatLatest = "No measurement yet";

    [ObservableProperty]
    private ChangeNote? bodyFatChange;

    [ObservableProperty]
    private string bodyFatHint = NoBodyFatHint;

    /// <summary>The Trends card's tab: weight, body fat, waist, hips, in the order of the tabs.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentTrend))]
    private int selectedTrendIndex;

    partial void OnSelectedTrendIndexChanged(int value) => ShowEntries();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentTrend))]
    private Trend? weightTrend;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentTrend))]
    private Trend? bodyFatTrend;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentTrend))]
    private Trend? waistTrend;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentTrend))]
    private Trend? hipsTrend;

    public Trend? CurrentTrend => SelectedTrendIndex switch { 1 => BodyFatTrend, 2 => WaistTrend, 3 => HipsTrend, _ => WeightTrend };

    // Every value of each tab, oldest first, as loaded; the flyout lists the selected tab's.
    private IReadOnlyList<BodyFatEntry> _bodyFatEntries = [];
    private IReadOnlyList<(DateOnly Day, string Value)> _weightDays = [];
    private IReadOnlyList<(DateOnly Day, string Value)> _waistDays = [];
    private IReadOnlyList<(DateOnly Day, string Value)> _hipsDays = [];

    /// <summary>Every value of the selected tab, newest first, for the flyout.</summary>
    [ObservableProperty]
    private IReadOnlyList<HistoryEntry> entries = [];

    public FlyoutViewModel EntriesFlyout { get; } = new() { Title = "Weight", Subtitle = "Every value, newest first" };

    // Each tab needs its own Axis objects; LiveCharts can't share one between X and Y.
    private readonly Axis[] _weightX = [Weekly()];
    private readonly Axis[] _weightY = [new Axis { Labeler = lbs => $"{lbs:0.#} lbs" }];
    private readonly Axis[] _waistX = [Weekly()];
    private readonly Axis[] _waistY = [new Axis { Labeler = inches => $"{inches:0.#} in" }];
    private readonly Axis[] _hipsX = [Weekly()];
    private readonly Axis[] _hipsY = [new Axis { Labeler = inches => $"{inches:0.#} in" }];

    // Measured now and then over the year, so the axis is by month rather than by week.
    private readonly Axis[] _bodyFatX = [new DateTimeAxis(TimeSpan.FromDays(30), date => date.ToString("MMM yyyy", CultureInfo.CurrentCulture))];
    private readonly Axis[] _bodyFatY = [new Axis { Labeler = percent => $"{percent:0.#}%" }];

    private static DateTimeAxis Weekly() => new(TimeSpan.FromDays(7), date => date.ToString("MMM d", CultureInfo.CurrentCulture));

    public override void OnNavigatedTo()
    {
        _ = LoadAsync();
        _ = LoadBodyFatAsync();
    }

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

    /// <summary>Weight and waist are entered here, from their cards, rather than on the Log page.</summary>
    [RelayCommand]
    private async Task AddMeasurementAsync(string key)
    {
        var metric = Metrics.All.First(m => m.Key == key);
        if (await _dialogs.ShowAsync(new MeasurementDialogViewModel(metric)) is not { } entry)
        {
            return;
        }

        try
        {
            await Task.Run(() => _store.Save(entry.Key, entry.Day, entry.Value));
            var amount = Helpers.WeightTrend.Amount(double.Parse(entry.Value, CultureInfo.InvariantCulture), metric.Unit ?? string.Empty);
            _snackbar.Show($"{metric.Text} {amount} saved for {BodyFat.Day(entry.Day)}.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not save {Key} for {Day}", entry.Key, entry.Day);
            _snackbar.Show("Could not save that value. Try again.");
        }

        await LoadAsync();
    }

    [RelayCommand]
    private async Task DeleteEntryAsync(HistoryEntry entry)
    {
        if (!await _dialogs.ConfirmAsync(
                "Delete this value?",
                $"{EntriesFlyout.Title} {entry.Amount} on {BodyFat.Day(entry.Day)} is removed. This can't be undone.",
                "Delete"))
        {
            return;
        }

        try
        {
            // Body fat has its own store; the others are measurements, where saving nothing removes the day's value.
            await Task.Run(() =>
            {
                if (entry.Key == BodyFatKey)
                {
                    _bodyFat.Delete(entry.Day);
                }
                else
                {
                    _store.Save(entry.Key, entry.Day, null);
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not delete {Key} of {Day}", entry.Key, entry.Day);
            _snackbar.Show("Could not delete the value. Try again.");
        }

        await (entry.Key == BodyFatKey ? LoadBodyFatAsync() : LoadAsync());
    }

    private const string BodyFatKey = "body_fat";

    private void ShowEntries()
    {
        static IReadOnlyList<HistoryEntry> Days(string key, IReadOnlyList<(DateOnly Day, string Value)> days, string unit) =>
            days.Reverse().Select(d => new HistoryEntry(
                key,
                d.Day,
                double.TryParse(d.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? Helpers.WeightTrend.Amount(v, unit) : d.Value,
                null)).ToList();

        (EntriesFlyout.Title, Entries) = SelectedTrendIndex switch
        {
            1 => ("Body fat", _bodyFatEntries.Reverse().Select(e => new HistoryEntry(BodyFatKey, e.MeasuredOn, BodyFat.Percent(e.Percent), e.Method)).ToList()),
            2 => ("Waist", Days(Metrics.WaistKey, _waistDays, "in")),
            3 => ("Hips", Days(Metrics.HipsKey, _hipsDays, "in")),
            _ => ("Weight", Days(Metrics.BodyWeightKey, _weightDays, "lbs")),
        };
    }

    private async Task LoadBodyFatAsync()
    {
        try
        {
            var entries = await Task.Run(_bodyFat.List);
            if (entries.Count > 0)
            {
                BodyFatLatest = BodyFat.Percent(entries[^1].Percent);
                BodyFatChange = entries.Count > 1 ? BodyFat.Change(entries[^2], entries[^1]) : null;
                BodyFatHint = entries.Count > 1 ? string.Empty : "Your first measurement.";
            }
            else
            {
                (BodyFatLatest, BodyFatChange, BodyFatHint) = ("No measurement yet", null, NoBodyFatHint);
            }

            _bodyFatEntries = entries;
            ShowEntries();
            BodyFatTrend = new Trend(
                entries.Count < 2 ? [] : Line(entries.Select(e => At(e.MeasuredOn, e.Percent)), "Body fat"),
                _bodyFatX,
                _bodyFatY,
                entries.Count == 0
                    ? []
                    :
                    [
                        new("Latest", BodyFat.Percent(entries[^1].Percent)),
                        new("Measured", BodyFat.Day(entries[^1].MeasuredOn)),
                        new("Change", entries.Count > 1 ? BodyFat.Change(entries[0], entries[^1]) : "—"),
                    ],
                BodyFat.Summary(entries) ?? "No body fat measurement yet. Add one whenever you measure it.");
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
            var today = DateOnly.FromDateTime(DateTime.Today);
            (_weightDays, _waistDays, _hipsDays, var workouts, var lastSync, var periods, var nextRoutine) = await Task.Run(() =>
            {
                var all = _routines.Periods();
                var routines = RoutinePeriods.ForRoutines(all, today) is { } current ? _routines.Routines(current.Id) : [];
                var next = RoutinePeriods.Next(routines.Select(r => r.Id).ToList(), _routines.LastRoutineId());
                return (_store.History(Metrics.BodyWeightKey),
                        _store.History(Metrics.WaistKey),
                        _store.History(Metrics.HipsKey),
                        _training.Workouts(week.AddDays(-56), week.AddDays(6)),
                        _hevy.LastSync(),
                        all,
                        routines.FirstOrDefault(r => r.Id == next)?.Title);
            });
            var weights = Helpers.WeightTrend.Build(_weightDays, firstDay);
            var waist = Helpers.WeightTrend.Build(_waistDays, firstDay);
            var hips = Helpers.WeightTrend.Build(_hipsDays, firstDay);
            ShowEntries();

            ProgramStatus = RoutinePeriods.Shown(periods, today) is { } period && Weeks.ProgramStatus(period.StartsOn, period.Weeks, today) is { } status
                ? $"{period.Name} · {status}"
                : null;

            var sessions = TrainingStats.SessionsPerWeek(workouts, [week], firstDay)[0];
            TrainingSessions = $"{sessions} this week";
            TrainingNote = HomeSummary.TrainingNote(workouts.Count > 0 ? workouts.Max(w => w.Date) : null, today, _training.IsSample, lastSync)
                + (nextRoutine is null ? string.Empty : $" Next: {nextRoutine}.");

            if (weights.Count > 0)
            {
                Weight = Helpers.WeightTrend.Lbs(weights[^1].Lbs);
                WeightChange = weights.Count > 1 ? Helpers.WeightTrend.Change(weights[^2], weights[^1]) : null;
                WeightHint = $"Average for the week of {weights[^1].Week:MMM d}.";
            }

            if (waist.Count > 0)
            {
                Waist = Helpers.WeightTrend.Amount(waist[^1].Lbs, "in");
                WaistChange = waist.Count > 1 ? Helpers.WeightTrend.Change(waist[^2], waist[^1], "in") : null;
                WaistHint = $"Average for the week of {waist[^1].Week:MMM d}.";
            }

            WeightTrend = WeeklyTrend(weights, "lbs", "Latest week", WeightLines(weights), _weightX, _weightY, "No weight logged yet. The chart starts once two weeks have a weigh-in.");
            WaistTrend = WeeklyTrend(waist, "in", "Latest week", SingleLine(waist, "Waist"), _waistX, _waistY, "No waist measurement logged yet.");
            HipsTrend = WeeklyTrend(hips, "in", "Latest week", SingleLine(hips, "Hips"), _hipsX, _hipsY, "No hips measurement logged yet.");
            HasHips = hips.Count > 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not load the Home page");
            _snackbar.Show("Could not load your week. Check the logs if this keeps happening.");
        }
    }

    // shortcut: the lines take the theme color when the page loads; Home is rebuilt on every visit, so a new theme shows next time.
    private SKColor ThemeColor() => new(_theme.PrimaryColor.R, _theme.PrimaryColor.G, _theme.PrimaryColor.B);

    private static Trend WeeklyTrend(IReadOnlyList<WeightPoint> points, string unit, string latest, ISeries[] series, Axis[] x, Axis[] y, string empty) =>
        new(
            series,
            x,
            y,
            points.Count == 0
                ? []
                :
                [
                    new(latest, Helpers.WeightTrend.Amount(points[^1].Lbs, unit)),
                    new("4-week average", Helpers.WeightTrend.Amount(points[^1].Average, unit)),
                    new("Change", points.Count > 1 ? Helpers.WeightTrend.Change(points[0], points[^1], unit) : "—"),
                ],
            Helpers.WeightTrend.Summary(points, unit) ?? empty);

    private ISeries[] WeightLines(IReadOnlyList<WeightPoint> points)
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

    // One line per measurement, without the average line, so waist and hips stay easy to read.
    private ISeries[] SingleLine(IReadOnlyList<WeightPoint> points, string name) =>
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
}

/// <summary>One value in the "All values" flyout: which metric (to delete it), the day, the amount with its unit, and an optional note.</summary>
public sealed record HistoryEntry(string Key, DateOnly Day, string Amount, string? Note);

/// <summary>One figure in the strip above the chart; the value is text or a <see cref="ChangeNote"/>.</summary>
public sealed record TrendFigure(string Label, object Value);

/// <summary>One tab of the Trends card. Description is the chart in one line, or why there is no chart yet.</summary>
public sealed record Trend(ISeries[] Series, Axis[] XAxes, Axis[] YAxes, IReadOnlyList<TrendFigure> Figures, string Description)
{
    /// <summary>A line needs two points.</summary>
    public bool HasChart => Series.Length > 0;
}

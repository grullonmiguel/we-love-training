using System.Globalization;
using System.IO;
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
/// Calories and macros over the last 8 weeks against her targets: daily calories with body weight under it on the same days,
/// daily protein, how many days were on target, and weekly macros. Each day is judged against the target in effect that day.
/// The food days come from <see cref="INutritionLog"/>, sample data until Cronometer exports are read; the import button
/// already keeps each export in the imports folder. Fresh on every visit.
/// </summary>
public sealed partial class NutritionViewModel : PageViewModelBase
{
    private const int WeekCount = 8;

    private readonly INutritionLog _log;
    private readonly ITargetStore _targets;
    private readonly IMeasurementStore _measurements;
    private readonly IImportService _imports;
    private readonly IFilePickerService _filePicker;
    private readonly IDialogService _dialogs;
    private readonly ISettingsService _settings;
    private readonly IThemeService _theme;
    private readonly ISnackbarService _snackbar;
    private readonly ILogger<NutritionViewModel> _logger;

    public NutritionViewModel(
        INutritionLog log,
        ITargetStore targets,
        IMeasurementStore measurements,
        IImportService imports,
        IFilePickerService filePicker,
        IDialogService dialogs,
        ISettingsService settings,
        IThemeService theme,
        ISnackbarService snackbar,
        ILogger<NutritionViewModel> logger)
    {
        _log = log;
        _targets = targets;
        _measurements = measurements;
        _imports = imports;
        _filePicker = filePicker;
        _dialogs = dialogs;
        _settings = settings;
        _theme = theme;
        _snackbar = snackbar;
        _logger = logger;
    }

    public override string Title => "Nutrition";

    // Fresh on every visit so the charts show the latest imported days.
    public override bool KeepAlive => false;

    public bool IsSample => _log.IsSample;

    [ObservableProperty]
    private ISeries[] caloriesSeries = [];

    [ObservableProperty]
    private string? caloriesSummary;

    [ObservableProperty]
    private ISeries[] proteinSeries = [];

    [ObservableProperty]
    private string? proteinSummary;

    /// <summary>Weekly average body weight, drawn under the calories on the same days.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWeight))]
    private ISeries[] weightSeries = [];

    public bool HasWeight => WeightSeries.Length > 0;

    [ObservableProperty]
    private string calorieAdherence = "No calorie target set. Add one in Settings.";

    [ObservableProperty]
    private string proteinAdherence = "No protein target set. Add one in Settings.";

    [ObservableProperty]
    private ISeries[] macroSeries = [];

    [ObservableProperty]
    private Axis[] macroXAxes = [new Axis()];

    public Axis[] MacroYAxes { get; } = [new Axis { MinLimit = 0, Labeler = g => $"{g:0} g" }];

    // Calories, protein and weight share the same days, so their X axes get the same limits on load.
    public Axis[] CaloriesXAxes { get; } = [DayAxis()];

    public Axis[] CaloriesYAxes { get; } = [new Axis { MinLimit = 0, Labeler = kcal => $"{kcal:#,0}" }];

    public Axis[] ProteinXAxes { get; } = [DayAxis()];

    public Axis[] ProteinYAxes { get; } = [new Axis { MinLimit = 0, Labeler = g => $"{g:0} g" }];

    public Axis[] WeightXAxes { get; } = [DayAxis()];

    public Axis[] WeightYAxes { get; } = [new Axis { Labeler = lbs => $"{lbs:0} lbs" }];

    public override void OnNavigatedTo() => _ = LoadAsync();

    [RelayCommand]
    private async Task ImportAsync()
    {
        var path = _filePicker.PickFile(
            "Import a Cronometer export",
            "Cronometer export (*.csv)|*.csv",
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + @"\Downloads");
        if (path is null)
        {
            return;
        }

        ImportResult result;
        try
        {
            result = await Task.Run(() => _imports.SaveOriginal("cronometer", path));
        }
        catch (InvalidDataException ex)
        {
            await _dialogs.ShowMessageAsync("Can't import this file", ex.Message);
            return;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not import {Path}", path);
            await _dialogs.ShowMessageAsync("Can't import this file", "The file couldn't be copied. Close it if it's open in another app, then try again.");
            return;
        }

        if (result.AlreadyImportedAt is { } earlier)
        {
            await _dialogs.ShowMessageAsync(
                "Already imported",
                $"This export was imported on {earlier.ToString("MMMM d, yyyy", CultureInfo.CurrentCulture)}. Nothing was copied again.");
            return;
        }

        _logger.LogInformation("Cronometer export saved as {StoredName}", result.StoredName);
        await _dialogs.ShowMessageAsync(
            "Export saved",
            $"{Path.GetFileName(path)} is kept unchanged in your imports folder. Reading Cronometer exports isn't built yet: it waits "
            + "for a real export to confirm its columns. Once it is, this file is read in and these charts show your own days.");
    }

    private async Task LoadAsync()
    {
        var firstDay = _settings.Current.WeekStartDay;
        var today = DateOnly.FromDateTime(DateTime.Today);
        var weeks = Weeks.Last(WeekCount, today, firstDay);
        var from = weeks[0];
        var to = today.AddDays(-1);

        IReadOnlyList<NutritionDay> days;
        IReadOnlyList<DatedTarget> calorieTargets;
        IReadOnlyList<DatedTarget> proteinTargets;
        IReadOnlyList<WeightPoint> weights;
        try
        {
            (days, calorieTargets, proteinTargets, weights) = await Task.Run(() =>
                (_log.Days(from, to),
                 _targets.History(TargetKind.Calories),
                 _targets.History(TargetKind.Protein),
                 WeightTrend.Build(_measurements.History(Metrics.BodyWeightKey), firstDay)));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not load the Nutrition page");
            _snackbar.Show("Could not load your food days. Check the logs if this keeps happening.");
            return;
        }

        var color = ThemeColor();
        var allDays = Enumerable.Range(0, to.DayNumber - from.DayNumber + 1).Select(from.AddDays).ToList();
        foreach (var axis in CaloriesXAxes.Concat(ProteinXAxes).Concat(WeightXAxes))
        {
            axis.MinLimit = Ticks(from.AddDays(-1));
            axis.MaxLimit = Ticks(to.AddDays(1));
        }

        CaloriesSeries = DailyWithTarget(days.Select(d => (d.Date, d.Calories)), allDays, calorieTargets, "Calories", color);
        ProteinSeries = DailyWithTarget(days.Select(d => (d.Date, d.Protein)), allDays, proteinTargets, "Protein", color);
        CaloriesSummary = NutritionStats.Summary(days.Select(d => d.Calories).ToList(), "kcal", DatedTargets.On(calorieTargets, today));
        ProteinSummary = NutritionStats.Summary(days.Select(d => d.Protein).ToList(), "g", DatedTargets.On(proteinTargets, today));

        CalorieAdherence = NutritionStats.Adherence(days.Select(d => (d.Calories, DatedTargets.On(calorieTargets, d.Date))), NutritionStats.CaloriesOnTarget)
            ?? "No calorie target set. Add one in Settings.";
        ProteinAdherence = NutritionStats.Adherence(days.Select(d => (d.Protein, DatedTargets.On(proteinTargets, d.Date))), NutritionStats.ProteinOnTarget)
            ?? "No protein target set. Add one in Settings.";

        var inRange = weights.Where(w => w.Week >= from.AddDays(-7)).ToList();
        WeightSeries = inRange.Count < 2 ? [] :
        [
            new LineSeries<ObservablePoint>
            {
                Name = "Weight",
                Values = inRange.Select(w => new ObservablePoint(Ticks(w.Week), w.Lbs)).ToList(),
                Stroke = new SolidColorPaint(color, 3),
                Fill = null,
                GeometrySize = 7,
                GeometryStroke = new SolidColorPaint(color, 3),
                GeometryFill = new SolidColorPaint(SKColors.White),
                LineSmoothness = 0,
            },
        ];

        var macros = NutritionStats.Weekly(days, weeks, firstDay);
        MacroXAxes = [new Axis { Labels = weeks.Select(w => w.ToString("MMM d", CultureInfo.CurrentCulture)).ToArray() }];
        MacroSeries =
        [
            Stacked("Protein", macros.Select(m => m.Protein), color),
            Stacked("Carbs", macros.Select(m => m.Carbs), color.WithAlpha(150)),
            Stacked("Fat", macros.Select(m => m.Fat), color.WithAlpha(80)),
        ];
    }

    // Bars for the logged days, and a dashed line for the target in effect each day (a gap where there was none).
    private static ISeries[] DailyWithTarget(
        IEnumerable<(DateOnly Date, double Value)> logged, IReadOnlyList<DateOnly> allDays, IReadOnlyList<DatedTarget> targets, string name, SKColor color) =>
    [
        new ColumnSeries<ObservablePoint>
        {
            Name = name,
            Values = logged.Select(d => new ObservablePoint(Ticks(d.Date), d.Value)).ToList(),
            Fill = new SolidColorPaint(color.WithAlpha(200)),
            MaxBarWidth = 14,
        },
        new LineSeries<ObservablePoint>
        {
            Name = "Target",
            Values = allDays.Select(day => new ObservablePoint(Ticks(day), DatedTargets.On(targets, day))).ToList(),
            Stroke = new SolidColorPaint(color, 2) { PathEffect = new DashEffect([6, 4]) },
            Fill = null,
            GeometrySize = 0,
            LineSmoothness = 0,
            IsHoverable = false,
        },
    ];

    private static StackedColumnSeries<double> Stacked(string name, IEnumerable<double> values, SKColor color) => new()
    {
        Name = name,
        Values = values.Select(v => Math.Round(v)).ToArray(),
        Fill = new SolidColorPaint(color),
        MaxBarWidth = 36,
    };

    private static DateTimeAxis DayAxis() => new(TimeSpan.FromDays(1), date => date.ToString("MMM d", CultureInfo.CurrentCulture));

    private static double Ticks(DateOnly day) => day.ToDateTime(TimeOnly.MinValue).Ticks;

    // shortcut: the charts take the theme color when the page loads; the page is rebuilt on every visit, so a new theme shows next time.
    private SKColor ThemeColor() => new(_theme.PrimaryColor.R, _theme.PrimaryColor.G, _theme.PrimaryColor.B);
}

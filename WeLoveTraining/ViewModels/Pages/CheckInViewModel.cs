using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.Kernel;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.Painting.Effects;
using Microsoft.Extensions.Logging;
using SkiaSharp;
using WeLoveTraining.Helpers;
using WeLoveTraining.Models;
using WeLoveTraining.Services.Interfaces;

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
/// This week's check-in form, with the earlier weeks listed under it; opening one shows it in the same form for editing. Every valid answer is saved as she types, so a draft survives closing the app;
/// Submit marks the week as done. Keep-alive (the default), so moving to another page loses nothing either.
/// The page shows at once; the saved answers are read in the background and the cards are added one by one after.
/// </summary>
public sealed partial class CheckInViewModel : PageViewModelBase
{
    private readonly ICheckInStore _store;
    private readonly ISnackbarService _snackbar;
    private readonly IThemeService _theme;
    private readonly ILogger<CheckInViewModel> _logger;

    // The current week when the form last loaded; a new week starting while the page stays alive reloads it.
    private DateOnly _currentWeekAtLoad;

    public CheckInViewModel(ICheckInStore store, ISnackbarService snackbar, IThemeService theme, ILogger<CheckInViewModel> logger)
    {
        _store = store;
        _snackbar = snackbar;
        _theme = theme;
        _logger = logger;
    }

    public override string Title => "Check-in";

    /// <summary>The Monday that starts this check-in's week.</summary>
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

    /// <summary>Every saved week except the current one, newest first.</summary>
    public ObservableCollection<PastCheckIn> History { get; } = [];

    /// <summary>Body weight and its 4-week average, one point per week with a weight.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWeightTrend))]
    private ISeries[] weightSeries = [];

    /// <summary>The chart in one line; null until a week has a weight.</summary>
    [ObservableProperty]
    private string? weightSummary;

    /// <summary>A line needs two weeks with a weight.</summary>
    public bool HasWeightTrend => WeightSeries.Length > 0;

    public Axis[] WeightXAxes { get; } = [new DateTimeAxis(TimeSpan.FromDays(7), date => date.ToString("MMM d", CultureInfo.CurrentCulture))];

    public Axis[] WeightYAxes { get; } = [new Axis { Labeler = lbs => $"{lbs:0} lbs" }];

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
        History.Clear();
        foreach (var item in saved.Where(s => s.WeekStart != current))
        {
            var weight = double.TryParse(item.BodyWeight, NumberStyles.Float, CultureInfo.InvariantCulture, out var lbs)
                ? $"{lbs.ToString("0.#", CultureInfo.CurrentCulture)} lbs"
                : "No weight";
            var status = item.SubmittedAt is { } at ? $"Submitted {at:MMM d}" : "Not submitted";
            History.Add(new PastCheckIn(item.WeekStart, $"Week of {LongWeek(item.WeekStart)}", weight, status));
        }

        ShowWeightTrend(WeightTrend.Build(saved));
    }

    // shortcut: the line takes the theme color when the chart is built; a new theme shows on the next load or weight change.
    private void ShowWeightTrend(IReadOnlyList<WeightPoint> points)
    {
        WeightSummary = WeightTrend.Summary(points);
        if (points.Count < 2)
        {
            WeightSeries = [];
            return;
        }

        var color = new SKColor(_theme.PrimaryColor.R, _theme.PrimaryColor.G, _theme.PrimaryColor.B);
        static Coordinate At(DateOnly week, double lbs) => new(week.ToDateTime(TimeOnly.MinValue).Ticks, lbs);
        WeightSeries =
        [
            new LineSeries<WeightPoint>
            {
                Name = "Weight",
                Values = points,
                Mapping = (point, _) => At(point.Week, point.Lbs),
                Stroke = new SolidColorPaint(color, 3),
                Fill = null,
                GeometrySize = 9,
                GeometryStroke = new SolidColorPaint(color, 3),
                GeometryFill = new SolidColorPaint(SKColors.White),
                LineSmoothness = 0,
            },
            new LineSeries<WeightPoint>
            {
                Name = "4-week average",
                Values = points,
                Mapping = (point, _) => At(point.Week, point.Average),
                Stroke = new SolidColorPaint(color.WithAlpha(140), 2) { PathEffect = new DashEffect([6, 4]) },
                Fill = null,
                GeometrySize = 0,
                LineSmoothness = 0,
            },
        ];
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
                // Keep the past check-ins list and the chart in step with the weight as she types it.
                ShowHistory(_store.List());
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not save check-in answer {Key}", questionKey);
            _snackbar.Show("Could not save that answer. Check the logs if this keeps happening.");
        }
    }

    // shortcut: weeks start on Monday; make the start day a setting if her check-in day turns out to be different.
    internal static DateOnly CurrentWeekStart()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        return today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
    }
}

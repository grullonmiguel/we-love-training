using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using WeLoveTraining.Helpers;
using WeLoveTraining.Models;
using WeLoveTraining.Services.Interfaces;
using WeLoveTraining.ViewModels.Dialogs;

namespace WeLoveTraining.ViewModels.Pages;

/// <summary>A titled row of cards on the Log page.</summary>
public sealed record LogGroup(string Name, IReadOnlyList<LogCard> Cards)
{
    public string? Icon => Metrics.GroupIcons.GetValueOrDefault(Name);
}

/// <summary>One metric's card: its latest value and the day it was logged.</summary>
public sealed record LogCard(Metric Metric, string Value, string Hint);

/// <summary>
/// A card per metric with its latest value. Clicking one opens a dialog for today's value, or an earlier day's; every
/// value stands on its own, so she logs only what she has. Weight and waist are entered from their cards on Home.
/// </summary>
public sealed partial class LogViewModel : PageViewModelBase
{
    private readonly IMeasurementStore _store;
    private readonly IDialogService _dialogs;
    private readonly ISnackbarService _snackbar;
    private readonly ILogger<LogViewModel> _logger;

    public LogViewModel(IMeasurementStore store, IDialogService dialogs, ISnackbarService snackbar, ILogger<LogViewModel> logger)
    {
        _store = store;
        _dialogs = dialogs;
        _snackbar = snackbar;
        _logger = logger;
    }

    public const string NotesGroup = "Notes";

    public override string Title => "Log";

    [ObservableProperty]
    private IReadOnlyList<LogGroup> groups = [];

    // Reloaded on every visit: a restored backup or a value from Home must show.
    public override void OnNavigatedTo() => _ = LoadAsync();

    [RelayCommand]
    private async Task AddAsync(Metric metric)
    {
        // shortcut: reads the chosen day on the UI thread; one small SQLite query, move off it if the dialog ever lags.
        var dialog = new MeasurementDialogViewModel(metric, day => _store.List(day, day).FirstOrDefault(m => m.Key == metric.Key)?.Value);
        if (await _dialogs.ShowAsync(dialog) is not { } entry)
        {
            return;
        }

        try
        {
            // An empty value removes the day's value.
            await Task.Run(() => _store.Save(entry.Key, entry.Day, entry.Value));
            _snackbar.Show($"{metric.Text} {(entry.Value.Length == 0 ? "removed" : "saved")} for {BodyFat.Day(entry.Day)}.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not save {Key} for {Day}", entry.Key, entry.Day);
            _snackbar.Show("Could not save that value. Try again.");
        }

        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            var metrics = Metrics.All.Where(m => m.Key is not (Metrics.BodyWeightKey or Metrics.WaistKey)).ToList();
            var history = await Task.Run(() => metrics.ToDictionary(m => m.Key, m => _store.History(m.Key)));
            // Her day's numbers first, then the occasional measurements, then the notes (pain) at the bottom.
            Groups = metrics.GroupBy(m => m.Weekly == WeeklyFigure.Notes ? NotesGroup : m.Group)
                .OrderBy(group => group.Key switch { NotesGroup => 2, Metrics.MeasurementsGroup => 1, _ => 0 })
                .Select(group => new LogGroup(group.Key, group.Select(m => Card(m, history[m.Key])).ToList()))
                .ToList();
        }
        catch (Exception ex)
        {
            Groups = [];
            _logger.LogError(ex, "Could not load the log");
            _snackbar.Show("Could not load the log. Check the logs if this keeps happening.");
        }
    }

    private static LogCard Card(Metric metric, IReadOnlyList<(DateOnly Day, string Value)> days)
    {
        if (days.Count == 0)
        {
            return new LogCard(metric, "—", "Click to add.");
        }

        var (day, value) = days[^1];
        var shown = metric.Weekly != WeeklyFigure.Notes && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
            ? WeightTrend.Amount(number, metric.Unit ?? string.Empty).Trim()
            : value;
        return new LogCard(metric, shown, day == DateOnly.FromDateTime(DateTime.Today) ? "Today" : BodyFat.Day(day));
    }
}

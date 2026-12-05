using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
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

/// <summary>
/// This week's check-in form. Every valid answer is saved as she types, so a draft survives closing the app;
/// Submit marks the week as done. Keep-alive (the default), so moving to another page loses nothing either.
/// The page shows at once; the saved answers are read in the background and the cards are added one by one after.
/// </summary>
public sealed partial class CheckInViewModel : PageViewModelBase
{
    private readonly ICheckInStore _store;
    private readonly ISnackbarService _snackbar;
    private readonly ILogger<CheckInViewModel> _logger;

    public CheckInViewModel(ICheckInStore store, ISnackbarService snackbar, ILogger<CheckInViewModel> logger)
    {
        _store = store;
        _snackbar = snackbar;
        _logger = logger;
    }

    public override string Title => "Check-in";

    /// <summary>The Monday that starts this check-in's week.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WeekLabel))]
    private DateOnly weekStart;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusLabel), nameof(IsSubmitted))]
    private DateTime? submittedAt;

    /// <summary>True once every card is on the page; Submit waits for it.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SubmitCommand))]
    private bool isLoaded;

    public ObservableCollection<CheckInGroup> Groups { get; } = [];

    public string WeekLabel => $"Week of {WeekStart:dddd, MMMM d}";

    public bool IsSubmitted => SubmittedAt is not null;

    public string StatusLabel => SubmittedAt is { } at ? $"Submitted {at:MMM d, h:mm tt}" : "Draft";

    // First visit, or the page stayed alive into a new week: load that week's form.
    public override void OnNavigatedTo()
    {
        if (CurrentWeekStart() != WeekStart)
        {
            _ = LoadAsync();
        }
    }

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
            _snackbar.Show("Check-in submitted. Nice work!");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not submit the check-in for {Week}", WeekStart);
            _snackbar.Show("Could not submit the check-in. Your answers are kept; try again.");
        }
    }

    private async Task LoadAsync()
    {
        IsLoaded = false;
        Groups.Clear();
        var week = CurrentWeekStart();
        WeekStart = week;

        try
        {
            // The first read also loads SQLite and checks the schema: keep it off the UI thread.
            var saved = await Task.Run(() => _store.Get(week));
            SubmittedAt = saved?.SubmittedAt;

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
            _snackbar.Show("Could not load this week's check-in. Check the logs if this keeps happening.");
        }
    }

    private void SaveAnswer(string questionKey, string? value)
    {
        try
        {
            _store.SaveAnswer(WeekStart, questionKey, value);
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

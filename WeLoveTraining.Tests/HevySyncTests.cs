using Dapper;
using Microsoft.Extensions.Logging.Abstractions;
using WeLoveTraining.Models;
using WeLoveTraining.Services;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Tests;

/// <summary>The sync against a fake Hevy and a real database in a temp folder.</summary>
public sealed class HevySyncTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"wlt-test-{Guid.NewGuid():N}");
    private readonly Database _database;
    private readonly HevyStore _store;
    private readonly RoutineStore _routines;
    private readonly ImportService _imports;
    private readonly FakeHevy _hevy = new();
    private readonly HevySync _sync;

    public HevySyncTests()
    {
        Directory.CreateDirectory(_folder);
        _database = new Database(NullLogger<Database>.Instance, Path.Combine(_folder, "training.db"));
        _store = new HevyStore(_database);
        _imports = new ImportService(_database, Path.Combine(_folder, "imports"));
        _routines = new RoutineStore(_database, new NoSettings());
        _sync = new HevySync(_hevy, _store, _routines, _imports);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(_folder, recursive: true);
    }

    private sealed class NoSettings : ISettingsService
    {
        public AppSettings Current { get; } = new();

        public void Save()
        {
        }
    }

    private sealed class FakeHevy : IHevyClient
    {
        public List<HevyRoutine> Routines { get; } = [];

        public List<List<HevyWorkout>> WorkoutPages { get; } = [];

        public List<List<HevyWorkoutEvent>> EventPages { get; } = [];

        public List<HevyExerciseTemplate> Templates { get; } = [];

        public List<DateTimeOffset> EventsAskedSince { get; } = [];

        public int TemplateReads { get; private set; }

        public int? FailOnWorkoutPage { get; set; }

        public Task<HevyUser> GetUserAsync(CancellationToken cancellationToken = default) => Task.FromResult(new HevyUser(true, "lbs"));

        public Task<HevyPage<HevyWorkout>> GetWorkoutsAsync(int page, CancellationToken cancellationToken = default) =>
            page == FailOnWorkoutPage ? throw new HevyException("Too many requests to Hevy.") : Page(WorkoutPages, page);

        public Task<HevyPage<HevyWorkoutEvent>> GetWorkoutEventsAsync(DateTimeOffset since, int page, CancellationToken cancellationToken = default)
        {
            EventsAskedSince.Add(since);
            return Page(EventPages, page);
        }

        public Task<HevyPage<HevyRoutine>> GetRoutinesAsync(int page, CancellationToken cancellationToken = default) => Page([Routines], page);

        public Task<HevyPage<HevyExerciseTemplate>> GetExerciseTemplatesAsync(int page, CancellationToken cancellationToken = default)
        {
            TemplateReads++;
            return Page([Templates], page);
        }

        // Each page's JSON is distinct, as Hevy's would be, so every page is kept in imports\.
        private static Task<HevyPage<T>> Page<T>(List<List<T>> pages, int page) =>
            Task.FromResult(new HevyPage<T>(page, pages.Count, page <= pages.Count ? pages[page - 1] : [], $$"""{"page":{{page}},"id":"{{Guid.NewGuid()}}"}"""));
    }

    private static HevyWorkout Workout(string id, string templateId = "SQ") =>
        new(id, id, null, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch,
            [new HevyExercise(templateId, templateId, null, null, null, [new HevySet("normal", 40, 8, null, null, null)])]);

    private IEnumerable<string> WorkoutIds()
    {
        using var connection = _database.Open();
        return connection.Query<string>("SELECT id FROM hevy_workouts ORDER BY id;").ToList();
    }

    [Fact]
    public async Task First_sync_reads_every_page_and_keeps_each_original()
    {
        _hevy.Templates.Add(new("SQ", "Squat", "weight_reps", "quadriceps", "barbell", false));
        _hevy.WorkoutPages.Add([Workout("w1"), Workout("w2")]);
        _hevy.WorkoutPages.Add([Workout("w3")]);
        var before = DateTimeOffset.UtcNow.AddSeconds(-1);

        var result = await _sync.SyncAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(new HevySyncResult(3, 0), result);
        Assert.Equal(["w1", "w2", "w3"], WorkoutIds());
        Assert.Single(_store.ExerciseTemplates());
        Assert.Equal(3, Directory.GetFiles(_imports.ImportsFolder, "hevy-*").Length); // 1 exercises page, 2 workout pages
        Assert.InRange(_store.LastSync()!.Value, before, DateTimeOffset.UtcNow);
        Assert.Empty(_hevy.EventsAskedSince);
    }

    [Fact]
    public async Task Later_syncs_apply_changes_since_the_last_one_in_order()
    {
        _hevy.Templates.Add(new("SQ", "Squat", "weight_reps", "quadriceps", "barbell", false));
        _hevy.WorkoutPages.Add([Workout("w1"), Workout("w2")]);
        await _sync.SyncAsync(cancellationToken: TestContext.Current.CancellationToken);
        var last = _store.LastSync()!.Value;

        _hevy.EventPages.Add(
        [
            new("deleted", null, "w1"),
            new("updated", Workout("w3"), null),
            new("updated", Workout("w4"), null),
        ]);
        _hevy.EventPages.Add([new("deleted", null, "w4")]);
        var result = await _sync.SyncAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(new HevySyncResult(2, 2), result);
        Assert.Equal(["w2", "w3"], WorkoutIds());
        Assert.Equal(last.AddMinutes(-5), _hevy.EventsAskedSince[0]);
    }

    [Fact]
    public async Task Every_sync_reads_the_exercise_list_again()
    {
        _hevy.WorkoutPages.Add([Workout("w1")]);
        await _sync.SyncAsync(cancellationToken: TestContext.Current.CancellationToken);

        _hevy.Templates.Add(new("C1", "Banded hip thrust", "weight_reps", "glutes", "other", true));
        _hevy.EventPages.Add([new("updated", Workout("w2", "C1"), null)]);
        await _sync.SyncAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(2, _hevy.TemplateReads);
        Assert.Equal("C1", Assert.Single(_store.ExerciseTemplates()).Id);
    }

    [Fact]
    public async Task A_failure_keeps_what_was_saved_and_the_next_sync_starts_over()
    {
        _hevy.WorkoutPages.Add([Workout("w1")]);
        _hevy.WorkoutPages.Add([Workout("w2")]);
        _hevy.FailOnWorkoutPage = 2;

        await Assert.ThrowsAsync<HevyException>(() => _sync.SyncAsync(cancellationToken: TestContext.Current.CancellationToken));

        Assert.Equal(["w1"], WorkoutIds());
        Assert.Null(_store.LastSync());

        _hevy.FailOnWorkoutPage = null;
        Assert.Equal(new HevySyncResult(2, 0), await _sync.SyncAsync(cancellationToken: TestContext.Current.CancellationToken));
        Assert.Equal(["w1", "w2"], WorkoutIds());
    }

    [Fact]
    public async Task An_empty_account_syncs()
    {
        Assert.Equal(new HevySyncResult(0, 0), await _sync.SyncAsync(cancellationToken: TestContext.Current.CancellationToken));
        Assert.NotNull(_store.LastSync());
    }

    [Fact]
    public void The_training_log_reads_synced_sets_in_lbs_on_her_local_day()
    {
        // 11:30 pm her time on Dec 1, which is already Dec 2 in UTC west of Greenwich.
        var lateEvening = new DateTimeOffset(new DateTime(2026, 12, 1, 23, 30, 0, DateTimeKind.Local));
        HevySet Set(string type, double? kg, double? reps) => new(type, kg, reps, null, null, null);
        _store.SaveExerciseTemplates([new("HT", "Hip Thrust (Barbell)", "weight_reps", "glutes", "barbell", false)]);
        _store.SaveWorkouts(
        [
            new("w1", "Lower", null, lateEvening, lateEvening.AddHours(1), lateEvening,
            [
                new("Hip Thrust (Barbell)", "HT", null, null, null, [Set("warmup", 20, 10), Set("normal", 61.235, 8), Set("failure", 61.235, 6)]),
                new("Custom lunge", "C9", null, null, null, [Set("normal", 10, 12)]),
                new("Plank", "PL", null, null, null, [Set("normal", null, null)]),
            ]),
            new("w2", "Walk", null, lateEvening.AddDays(1), lateEvening.AddDays(1), lateEvening, [new("Plank", "PL", null, null, null, [Set("normal", null, null)])]),
        ]);
        var log = new HevyTrainingLog(_database);

        var workout = Assert.Single(log.Workouts(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 1)));

        Assert.Equal(new DateOnly(2026, 12, 1), workout.Date);
        Assert.Equal(
            [new WorkoutSet("Hip Thrust (Barbell)", "Glutes", 135, 8), new WorkoutSet("Hip Thrust (Barbell)", "Glutes", 135, 6), new WorkoutSet("Custom lunge", "Other", 22, 12)],
            workout.Sets);

        // A session with no weighted sets still counts as a session.
        var walk = Assert.Single(log.Workouts(new DateOnly(2026, 12, 2), new DateOnly(2026, 12, 2)));
        Assert.Empty(walk.Sets);
        Assert.False(log.IsSample);
    }

    [Theory]
    [InlineData("lower_back", "Lower back")]
    [InlineData("glutes", "Glutes")]
    [InlineData(null, "Other")]
    public void Muscle_groups_read_as_words(string? hevy, string shown) => Assert.Equal(shown, HevyTrainingLog.MuscleGroup(hevy));

    [Fact]
    public async Task Routines_are_copied_into_the_running_period_else_the_next_one()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        _routines.Save(new RoutinePeriod(0, "Program 1", today.AddDays(-56), 4, DateOnly.MaxValue)); // ended 4 weeks ago
        var routine = new HevyRoutine("r1", "Lower A", null, DateTimeOffset.UnixEpoch,
            [new HevyExercise("Squat", "SQ", "Demo: https://example.com", 90, null, [new HevySet("normal", null, null, null, null, new HevyRepRange(8, 12))])]);
        _hevy.Routines.Add(routine);

        await _sync.SyncAsync(cancellationToken: TestContext.Current.CancellationToken);
        var ended = _routines.Periods()[0];
        Assert.Empty(_routines.Routines(ended.Id));

        // Between periods, the one starting tomorrow gets them.
        _routines.Save(new RoutinePeriod(0, "Program 3", today.AddDays(1), 4, DateOnly.MaxValue));
        await _sync.SyncAsync(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Single(_routines.Routines(_routines.Periods()[1].Id));

        _routines.Save(new RoutinePeriod(0, "Program 2", today.AddDays(-7), 4, DateOnly.MaxValue));
        await _sync.SyncAsync(cancellationToken: TestContext.Current.CancellationToken);
        var running = _routines.Periods()[1];

        var saved = Assert.Single(_routines.Routines(running.Id));
        Assert.Equal(routine.Title, saved.Title);
        Assert.Equal(routine.Exercises[0].Sets[0], saved.Exercises[0].Sets[0]);
        Assert.Empty(_routines.Routines(ended.Id));
    }
}

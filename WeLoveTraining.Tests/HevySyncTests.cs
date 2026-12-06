using Dapper;
using Microsoft.Extensions.Logging.Abstractions;
using WeLoveTraining.Services;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Tests;

/// <summary>The sync against a fake Hevy and a real database in a temp folder.</summary>
public sealed class HevySyncTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"wlt-test-{Guid.NewGuid():N}");
    private readonly Database _database;
    private readonly HevyStore _store;
    private readonly ImportService _imports;
    private readonly FakeHevy _hevy = new();
    private readonly HevySync _sync;

    public HevySyncTests()
    {
        Directory.CreateDirectory(_folder);
        _database = new Database(NullLogger<Database>.Instance, Path.Combine(_folder, "training.db"));
        _store = new HevyStore(_database);
        _imports = new ImportService(_database, Path.Combine(_folder, "imports"));
        _sync = new HevySync(_hevy, _store, _imports);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(_folder, recursive: true);
    }

    private sealed class FakeHevy : IHevyClient
    {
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

        public Task<HevyPage<HevyRoutine>> GetRoutinesAsync(int page, CancellationToken cancellationToken = default) => Page(new List<List<HevyRoutine>>(), page);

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
        Assert.Equal(1, _hevy.TemplateReads); // no new exercise, so the list isn't read again
    }

    [Fact]
    public async Task An_unknown_exercise_reads_the_list_again()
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
}

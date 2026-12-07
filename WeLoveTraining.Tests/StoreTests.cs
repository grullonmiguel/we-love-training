using Microsoft.Extensions.Logging.Abstractions;
using WeLoveTraining.Helpers;
using WeLoveTraining.Models;
using WeLoveTraining.Services;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Tests;

/// <summary>The stores against a real SQLite file in a temp folder, migrated from scratch.</summary>
public sealed class StoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"wlt-test-{Guid.NewGuid():N}");
    private readonly Database _database;

    public StoreTests()
    {
        Directory.CreateDirectory(_folder);
        _database = new Database(NullLogger<Database>.Instance, Path.Combine(_folder, "training.db"));
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(_folder, recursive: true);
    }

    private sealed class FakeSettings : ISettingsService
    {
        public AppSettings Current { get; } = new();

        public int Saves { get; private set; }

        public void Save() => Saves++;
    }

#pragma warning disable CS0618 // Writes the legacy target properties the carry-over reads.
    [Fact]
    public void Targets_carry_over_from_settings_once_and_keep_their_history()
    {
        var settings = new FakeSettings();
        settings.Current.CalorieTarget = 1800;
        var store = new TargetStore(_database, settings);

        // The old setting counts from the beginning, and is cleared from the settings file.
        Assert.Equal([new DatedTarget(DateOnly.MinValue, 1800)], store.History(TargetKind.Calories));
        Assert.Empty(store.History(TargetKind.Protein));
        Assert.Null(settings.Current.CalorieTarget);
        Assert.Equal(1, settings.Saves);

        var dec1 = new DateOnly(2026, 12, 1);
        store.Set(TargetKind.Calories, 1700, dec1);
        store.Set(TargetKind.Calories, 1650, dec1); // same day: replaces
        var history = store.History(TargetKind.Calories);

        Assert.Equal(2, history.Count);
        Assert.Equal(1800, DatedTargets.On(history, new DateOnly(2026, 11, 30)));
        Assert.Equal(1650, DatedTargets.On(history, dec1));
        Assert.Equal(1650, DatedTargets.On(history, new DateOnly(2027, 1, 1)));
    }
#pragma warning restore CS0618

    [Fact]
    public void DatedTargets_is_null_before_the_first_target_and_after_one_is_cleared()
    {
        DatedTarget[] history = [new(new DateOnly(2026, 11, 1), 120), new(new DateOnly(2026, 11, 15), null)];

        Assert.Null(DatedTargets.On(history, new DateOnly(2026, 10, 31)));
        Assert.Equal(120, DatedTargets.On(history, new DateOnly(2026, 11, 14)));
        Assert.Null(DatedTargets.On(history, new DateOnly(2026, 11, 15)));
    }

    [Fact]
    public void Body_fat_keeps_one_measurement_a_day_oldest_first()
    {
        var store = new BodyFatStore(_database);
        store.Save(new BodyFatEntry(new DateOnly(2026, 9, 3), 28.4, "Scale"));
        store.Save(new BodyFatEntry(new DateOnly(2026, 3, 2), 29.1, " "));
        store.Save(new BodyFatEntry(new DateOnly(2026, 9, 3), 28.0, "DEXA")); // same day: replaces

        Assert.Equal(
            [new BodyFatEntry(new DateOnly(2026, 3, 2), 29.1, null), new BodyFatEntry(new DateOnly(2026, 9, 3), 28.0, "DEXA")],
            store.List());

        store.Delete(new DateOnly(2026, 3, 2));
        Assert.Single(store.List());
    }

    [Fact]
    public void Measurements_keep_one_value_a_day_and_an_empty_value_removes_it()
    {
        var store = new MeasurementStore(_database);
        var dec1 = new DateOnly(2026, 12, 1);
        store.Save("water", dec1, "3");
        store.Save("water", dec1, "4");
        store.Save("waist", dec1.AddDays(1), "30");

        Assert.Equal([new Measurement("water", dec1, "4")], store.List(dec1, dec1));
        Assert.Equal([(dec1, "4")], store.History("water"));

        store.Save("water", dec1, " ");
        Assert.Empty(store.History("water"));
    }

    [Fact]
    public void Import_copies_a_file_once_and_refuses_files_that_are_not_exports()
    {
        var imports = new ImportService(_database, Path.Combine(_folder, "imports"));
        var export = Path.Combine(_folder, "dailysummary.csv");
        File.WriteAllText(export, "Date,Energy (kcal)\n2026-12-01,1800\n");

        var first = imports.SaveOriginal("cronometer", export);
        var again = imports.SaveOriginal("cronometer", export);

        Assert.Null(first.AlreadyImportedAt);
        Assert.Equal(File.ReadAllText(export), File.ReadAllText(Path.Combine(imports.ImportsFolder, first.StoredName)));
        Assert.NotNull(again.AlreadyImportedAt);
        Assert.Single(Directory.GetFiles(imports.ImportsFolder));

        var empty = Path.Combine(_folder, "empty.csv");
        File.WriteAllText(empty, string.Empty);
        var notCsv = Path.Combine(_folder, "export.xlsx");
        File.WriteAllText(notCsv, "x");
        Assert.Throws<InvalidDataException>(() => imports.SaveOriginal("cronometer", empty));
        Assert.Throws<InvalidDataException>(() => imports.SaveOriginal("cronometer", notCsv));
    }

    [Fact]
    public void Downloads_are_kept_once_by_content()
    {
        var imports = new ImportService(_database, Path.Combine(_folder, "imports"));

        var first = imports.SaveDownload("hevy", "workouts-page-1.json", """{"page":1}""");
        var again = imports.SaveDownload("hevy", "workouts-page-1.json", """{"page":1}""");
        var changed = imports.SaveDownload("hevy", "workouts-page-1.json", """{"page":1,"x":2}""");

        Assert.Null(first.AlreadyImportedAt);
        Assert.Equal("""{"page":1}""", File.ReadAllText(Path.Combine(imports.ImportsFolder, first.StoredName)));
        Assert.NotNull(again.AlreadyImportedAt);
        Assert.Null(changed.AlreadyImportedAt);
        Assert.Equal(2, Directory.GetFiles(imports.ImportsFolder).Length);
    }

    private static HevyWorkout Workout(string id, string title, params HevyExercise[] exercises) =>
        new(id, title, "r1", new DateTimeOffset(2026, 12, 1, 7, 0, 0, TimeSpan.FromHours(-5)), new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.FromHours(-5)),
            DateTimeOffset.UnixEpoch, exercises);

    private static HevyExercise Exercise(string templateId, params double[] kgs) =>
        new(templateId, templateId, null, null, null, kgs.Select(kg => new HevySet("normal", kg, 8, null, null, null)).ToList());

    [Fact]
    public void Hevy_workouts_replace_by_id_and_delete_with_their_sets()
    {
        var store = new HevyStore(_database);
        store.SaveWorkouts([Workout("w1", "Lower", Exercise("SQ", 40, 42.5), Exercise("RDL", 30)), Workout("w2", "Upper", Exercise("BP", 20))]);

        // A re-sync of w1 after she removed a set in Hevy: still one workout, now two sets.
        store.SaveWorkouts([Workout("w1", "Lower A", Exercise("SQ", 45), Exercise("RDL", 30))]);

        using var connection = _database.Open();
        Assert.Equal(
            [("w1", "Lower A", "2026-12-01T12:00:00Z"), ("w2", "Upper", "2026-12-01T12:00:00Z")],
            Dapper.SqlMapper.Query<(string, string, string)>(connection, "SELECT id, title, start_time FROM hevy_workouts ORDER BY id;"));
        Assert.Equal(
            [("SQ", 45.0), ("RDL", 30.0)],
            Dapper.SqlMapper.Query<(string, double)>(connection, "SELECT exercise_template_id, weight_kg FROM hevy_sets WHERE workout_id = 'w1' ORDER BY exercise_index, set_index;"));

        store.DeleteWorkout("w1");
        store.DeleteWorkout("unknown");

        Assert.Equal(["w2"], Dapper.SqlMapper.Query<string>(connection, "SELECT DISTINCT workout_id FROM hevy_sets;"));
        Assert.Equal(1L, Dapper.SqlMapper.ExecuteScalar<long>(connection, "SELECT count(*) FROM hevy_workouts;"));
    }

    [Fact]
    public void Hevy_exercise_templates_replace_by_id()
    {
        var store = new HevyStore(_database);
        store.SaveExerciseTemplates([new("SQ", "Squat", "weight_reps", "quadriceps", "barbell", false), new("C1", "Hip thrust (band)", "weight_reps", null, null, true)]);
        store.SaveExerciseTemplates([new("C1", "Banded hip thrust", "weight_reps", "glutes", "other", true, "https://example.com/t.jpg")]);

        Assert.Equal(
            [new HevyExerciseTemplate("C1", "Banded hip thrust", "weight_reps", "glutes", "other", true, "https://example.com/t.jpg"), new HevyExerciseTemplate("SQ", "Squat", "weight_reps", "quadriceps", "barbell", false)],
            store.ExerciseTemplates());
    }

#pragma warning disable CS0618 // Writes the legacy program properties the carry-over reads.
    [Fact]
    public void Routine_periods_carry_over_the_program_and_refuse_a_second_period_on_the_same_day()
    {
        var settings = new FakeSettings();
        settings.Current.ProgramStart = new DateOnly(2026, 11, 2);
        settings.Current.ProgramWeeks = "Intro, Carga, Carga, CHOQUE";
        var store = new RoutineStore(_database, settings);

        var program = Assert.Single(store.Periods());
        Assert.Equal(("Program", new DateOnly(2026, 11, 2), 4, new DateOnly(2026, 11, 29)), (program.Name, program.StartsOn, program.Weeks, program.EndsOn));
        Assert.Null(settings.Current.ProgramStart);
        Assert.Null(settings.Current.ProgramWeeks);
        Assert.Equal(1, settings.Saves);

        store.Save(program with { Name = "Program 1" });
        store.Save(new RoutinePeriod(0, " Program 2 ", new DateOnly(2026, 11, 23), 1, DateOnly.MaxValue));
        var ex = Assert.Throws<InvalidOperationException>(() => store.Save(new RoutinePeriod(0, "Again", new DateOnly(2026, 11, 23), 1, DateOnly.MaxValue)));
        Assert.Contains("Another period starts on that day", ex.Message);

        var periods = store.Periods();
        Assert.Equal(["Program 1", "Program 2"], periods.Select(p => p.Name));
        Assert.Equal(new DateOnly(2026, 11, 22), periods[0].EndsOn); // cut short by Program 2
    }
#pragma warning restore CS0618

    [Fact]
    public void Routine_snapshots_keep_her_order_and_sessions_count_by_routine()
    {
        var store = new RoutineStore(_database, new FakeSettings());
        store.Save(new RoutinePeriod(0, "P", new DateOnly(2026, 11, 2), 1, DateOnly.MaxValue));
        var id = store.Periods()[0].Id;
        HevyRoutine Routine(string rid) => new(rid, rid, null, DateTimeOffset.UnixEpoch, []);

        store.SaveRoutines(id, [Routine("b"), Routine("a")]);
        Assert.Equal(["b", "a"], store.Routines(id).Select(r => r.Id));

        store.MoveRoutine(id, "a", -1);
        store.MoveRoutine(id, "a", -1); // already first: nothing happens
        Assert.Equal(["a", "b"], store.Routines(id).Select(r => r.Id));

        // A sync in Hevy's order keeps hers; a new routine goes last, a removed one goes away.
        store.SaveRoutines(id, [Routine("c"), Routine("b"), Routine("a")]);
        Assert.Equal(["a", "b", "c"], store.Routines(id).Select(r => r.Id));
        store.SaveRoutines(id, [Routine("c"), Routine("a")]);
        Assert.Equal(["a", "c"], store.Routines(id).Select(r => r.Id));
        Assert.Null(store.LastRoutineId());

        HevyWorkout Workout(string wid, string? routine, int day) =>
            new(wid, wid, routine, new DateTimeOffset(new DateTime(2026, 11, day, 9, 0, 0, DateTimeKind.Local)), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, []);
        new HevyStore(_database).SaveWorkouts([Workout("w1", "a", 2), Workout("w2", "a", 4), Workout("w3", null, 5), Workout("w4", "a", 9)]);

        var sessions = store.SessionsByRoutine(new DateOnly(2026, 11, 2), new DateOnly(2026, 11, 8));
        Assert.Equal(2, sessions["a"]);
        Assert.Equal(1, sessions[""]);
        Assert.Equal(3, store.SessionsByRoutine(new DateOnly(2026, 11, 2), DateOnly.MaxValue)["a"]);
        Assert.Equal("a", store.LastRoutineId()); // w4 on Nov 9 is the latest with a routine
    }
}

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
}

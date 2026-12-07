using System.IO;
using Dapper;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using WeLoveTraining.Helpers;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Services;

/// <summary>
/// Opens training.db and brings its schema up to date on first use. The schema version is SQLite's user_version;
/// each entry in <see cref="Migrations"/> moves it up by one, inside a transaction, so a failed step changes nothing.
/// </summary>
public sealed class Database : IDatabase
{
    // Append new steps at the end; never edit or reorder a step that has shipped.
    private static readonly string[] Migrations =
    [
        // 1: weekly check-ins. Answers are keyed by question key, so the question list can change without a schema change.
        """
        CREATE TABLE check_ins (
            id           INTEGER PRIMARY KEY,
            week_start   TEXT NOT NULL UNIQUE,
            submitted_at TEXT NULL,
            updated_at   TEXT NOT NULL
        );
        CREATE TABLE check_in_answers (
            check_in_id  INTEGER NOT NULL REFERENCES check_ins(id) ON DELETE CASCADE,
            question_key TEXT NOT NULL,
            value        TEXT NULL,
            PRIMARY KEY (check_in_id, question_key)
        );
        """,

        // 2: targets with the day each starts (a null value: no target from that day), body fat measurements taken
        // any day, and the original files she imported (kept untouched in imports\; the hash spots a file imported twice).
        """
        CREATE TABLE targets (
            kind      TEXT NOT NULL,
            starts_on TEXT NOT NULL,
            value     INTEGER NULL,
            PRIMARY KEY (kind, starts_on)
        );
        CREATE TABLE body_fat (
            measured_on TEXT PRIMARY KEY,
            percent     REAL NOT NULL,
            method      TEXT NULL
        );
        CREATE TABLE imports (
            id            INTEGER PRIMARY KEY,
            source        TEXT NOT NULL,
            original_name TEXT NOT NULL,
            stored_name   TEXT NOT NULL,
            sha256        TEXT NOT NULL UNIQUE,
            imported_at   TEXT NOT NULL
        );
        """,

        // 3: workouts synced from Hevy, keyed by Hevy's ids so a re-sync replaces instead of duplicating. Sets are one row
        // each for chart queries; Hevy's downloads stay untouched in imports\. Times are UTC, weights kg as Hevy sends them.
        """
        CREATE TABLE hevy_workouts (
            id         TEXT PRIMARY KEY,
            routine_id TEXT NULL,
            title      TEXT NOT NULL,
            start_time TEXT NOT NULL,
            end_time   TEXT NOT NULL,
            updated_at TEXT NOT NULL
        );
        CREATE INDEX hevy_workouts_start_time ON hevy_workouts (start_time);
        CREATE TABLE hevy_sets (
            workout_id           TEXT NOT NULL REFERENCES hevy_workouts(id) ON DELETE CASCADE,
            exercise_index       INTEGER NOT NULL,
            set_index            INTEGER NOT NULL,
            exercise_template_id TEXT NOT NULL,
            title                TEXT NOT NULL,
            set_type             TEXT NOT NULL,
            weight_kg            REAL NULL,
            reps                 REAL NULL,
            rpe                  REAL NULL,
            PRIMARY KEY (workout_id, exercise_index, set_index)
        );
        CREATE TABLE hevy_exercise_templates (
            id                   TEXT PRIMARY KEY,
            title                TEXT NOT NULL,
            type                 TEXT NOT NULL,
            primary_muscle_group TEXT NULL,
            equipment            TEXT NULL,
            is_custom            INTEGER NOT NULL
        );
        """,

        // 4: when each source last synced, in the database (not settings.json) so a restored backup and its data agree.
        """
        CREATE TABLE syncs (
            source    TEXT PRIMARY KEY,
            synced_at TEXT NOT NULL
        );
        """,

        // 5: routine periods (the stretch a set of routines is followed: her 8-week program, then the next block) and a copy
        // of each Hevy routine as it was in a period. Hevy keeps no dates or older versions, so this is the only history.
        // A period's end is not stored: it is its length (one week per week type) or the day before the next one starts.
        """
        CREATE TABLE routine_periods (
            id         INTEGER PRIMARY KEY,
            name       TEXT NOT NULL,
            starts_on  TEXT NOT NULL UNIQUE,
            week_types TEXT NOT NULL
        );
        CREATE TABLE routine_snapshots (
            period_id  INTEGER NOT NULL REFERENCES routine_periods(id) ON DELETE CASCADE,
            routine_id TEXT NOT NULL,
            position   INTEGER NOT NULL,
            json       TEXT NOT NULL,
            PRIMARY KEY (period_id, routine_id)
        );
        """,

        // 6: every value is logged on its own, one per day, instead of in a weekly form. Weekly answers move to the day
        // their week started (the real day was never saved), and water goes from liters to 8 oz glasses. The check-in
        // tables stay: nothing reads them, but they hold the originals.
        """
        CREATE TABLE measurements (
            key         TEXT NOT NULL,
            measured_on TEXT NOT NULL,
            value       TEXT NOT NULL,
            PRIMARY KEY (key, measured_on)
        );
        INSERT INTO measurements (key, measured_on, value)
        SELECT a.question_key, c.week_start,
               CASE a.question_key
                   WHEN 'water' THEN CAST(CAST(round(CAST(a.value AS REAL) * 1000 / 236.588) AS INTEGER) AS TEXT)
                   ELSE a.value
               END
        FROM check_in_answers a
        JOIN check_ins c ON c.id = a.check_in_id
        WHERE a.value IS NOT NULL
          AND a.question_key IN ('body_weight', 'waist', 'hips', 'water', 'sleep_hours', 'other_workouts', 'pain');
        """,

        // 7: the link to each exercise's picture.
        "ALTER TABLE hevy_exercise_templates ADD COLUMN thumbnail_url TEXT NULL;",

        // 8: a period's length is a number of weeks instead of a list of week types (one per week). week_types stays for
        // the rows it came from; new rows write ''. 0 weeks means it runs until the next period starts.
        """
        ALTER TABLE routine_periods ADD COLUMN weeks INTEGER NOT NULL DEFAULT 0;
        UPDATE routine_periods
        SET weeks = CASE WHEN trim(week_types) = '' THEN 0
                         ELSE length(week_types) - length(replace(week_types, ',', '')) + 1 END;
        """,
    ];

    private readonly ILogger<Database> _logger;
    private readonly string _connectionString;
    private readonly string _folder;
    private readonly Lock _migrateLock = new();
    private bool _migrated;

    public Database(ILogger<Database> logger)
        : this(logger, Path.Combine(AppDefaults.DataFolder, "training.db"))
    {
    }

    /// <summary>A database at <paramref name="path"/> instead of the data folder (tests use a temp file).</summary>
    public Database(ILogger<Database> logger, string path)
    {
        _logger = logger;
        _folder = Path.GetDirectoryName(Path.GetFullPath(path))!;
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            ForeignKeys = true,
        }.ToString();
    }

    public SqliteConnection Open()
    {
        Directory.CreateDirectory(_folder);
        var connection = new SqliteConnection(_connectionString);
        connection.Open();

        lock (_migrateLock)
        {
            if (!_migrated)
            {
                Migrate(connection);
                _migrated = true;
            }
        }

        return connection;
    }

    public void BackUpTo(string path)
    {
        // VACUUM INTO refuses an existing file, so write beside the target and swap it in; a failed backup leaves the old one intact.
        var temp = path + ".tmp";
        File.Delete(temp);
        using (var connection = Open())
        {
            connection.Execute("VACUUM INTO @temp;", new { temp });
        }

        File.Move(temp, path, overwrite: true);
        _logger.LogInformation("Database backed up to {Path}", path);
    }

    public void RestoreFrom(string path)
    {
        BackUpTo(Path.Combine(_folder, "training.before-restore.db"));
        using var backup = OpenReadOnly(path);
        using var connection = Open();
        // SQLite's backup API copies every page, schema version included, in one step while other connections wait.
        backup.BackupDatabase(connection);
        _logger.LogInformation("Database restored from {Path}", path);
    }

    /// <summary>Null if <paramref name="path"/> is a backup this app can restore; otherwise why not, in words for her.</summary>
    public static string? CheckBackup(string path)
    {
        try
        {
            using var connection = OpenReadOnly(path);
            var version = connection.ExecuteScalar<int>("PRAGMA user_version;");
            if (version > Migrations.Length)
            {
                return "This backup is from a newer version of the app. Update the app, then restore it.";
            }

            var hasCheckIns = connection.ExecuteScalar<long>("SELECT count(*) FROM sqlite_master WHERE type = 'table' AND name = 'check_ins';") > 0;
            if (version == 0 || !hasCheckIns)
            {
                return "This file isn't a We Love Training backup.";
            }

            return connection.ExecuteScalar<string>("PRAGMA integrity_check;") == "ok"
                ? null
                : "This backup is damaged and can't be restored.";
        }
        catch (SqliteException)
        {
            return "This file isn't a We Love Training backup.";
        }
    }

    // No pooling, so the backup file isn't left open (and locked) after the check.
    private static SqliteConnection OpenReadOnly(string path)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false,
        }.ToString());
        connection.Open();
        return connection;
    }

    private void Migrate(SqliteConnection connection)
    {
        var version = connection.ExecuteScalar<int>("PRAGMA user_version;");
        if (version > Migrations.Length)
        {
            // A newer app version created this file; writing to it with older code could damage it.
            throw new InvalidOperationException(
                $"training.db is from a newer version of the app (schema {version}, this app knows {Migrations.Length}). Update the app.");
        }

        for (var step = version; step < Migrations.Length; step++)
        {
            using var transaction = connection.BeginTransaction();
            connection.Execute(Migrations[step], transaction: transaction);
            connection.Execute($"PRAGMA user_version = {step + 1};", transaction: transaction);
            transaction.Commit();
            _logger.LogInformation("Database schema updated to version {Version}", step + 1);
        }
    }
}

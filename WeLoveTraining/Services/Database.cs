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
    ];

    private readonly ILogger<Database> _logger;
    private readonly string _connectionString;
    private readonly Lock _migrateLock = new();
    private bool _migrated;

    public Database(ILogger<Database> logger)
    {
        _logger = logger;
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(AppDefaults.DataFolder, "training.db"),
            ForeignKeys = true,
        }.ToString();
    }

    public SqliteConnection Open()
    {
        Directory.CreateDirectory(AppDefaults.DataFolder);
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
        BackUpTo(Path.Combine(AppDefaults.DataFolder, "training.before-restore.db"));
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

using Microsoft.Data.Sqlite;
using WeLoveTraining.Services;

namespace WeLoveTraining.Services.Interfaces;

/// <summary>The app's SQLite file (training.db in the data folder). Stores use it; pages never do.</summary>
public interface IDatabase
{
    /// <summary>An open connection to an up-to-date database. Dispose it when done.</summary>
    SqliteConnection Open();

    /// <summary>Writes a consistent copy of the database to <paramref name="path"/>, replacing any file there. Safe while the app is running.</summary>
    void BackUpTo(string path);

    /// <summary>
    /// Replaces the database with the backup at <paramref name="path"/> (checked first with <see cref="Database.CheckBackup"/>),
    /// after saving the current data as training.before-restore.db. Restart the app afterwards so nothing holds the old data.
    /// </summary>
    void RestoreFrom(string path);
}

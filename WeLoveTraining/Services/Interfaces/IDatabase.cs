using Microsoft.Data.Sqlite;

namespace WeLoveTraining.Services.Interfaces;

/// <summary>The app's SQLite file (training.db in the data folder). Stores use it; pages never do.</summary>
public interface IDatabase
{
    /// <summary>An open connection to an up-to-date database. Dispose it when done.</summary>
    SqliteConnection Open();

    /// <summary>Writes a consistent copy of the database to <paramref name="path"/>, replacing any file there. Safe while the app is running.</summary>
    void BackUpTo(string path);
}

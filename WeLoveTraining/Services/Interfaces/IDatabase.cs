using Microsoft.Data.Sqlite;

namespace WeLoveTraining.Services.Interfaces;

/// <summary>The app's SQLite file (training.db in the data folder). Stores use it; pages never do.</summary>
public interface IDatabase
{
    /// <summary>An open connection to an up-to-date database. Dispose it when done.</summary>
    SqliteConnection Open();
}

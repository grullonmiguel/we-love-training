using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using Dapper;
using Microsoft.Data.Sqlite;
using WeLoveTraining.Helpers;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Services;

public sealed class ImportService : IImportService
{
    // Years of Cronometer exports are a few MB; anything far larger is not one.
    private const long MaxBytes = 50L * 1024 * 1024;

    private readonly IDatabase _database;

    public ImportService(IDatabase database)
        : this(database, Path.Combine(AppDefaults.DataFolder, "imports"))
    {
    }

    /// <summary>Originals go to <paramref name="importsFolder"/> instead of the data folder (tests use a temp folder).</summary>
    public ImportService(IDatabase database, string importsFolder)
    {
        _database = database;
        ImportsFolder = importsFolder;
    }

    public string ImportsFolder { get; }

    public ImportResult SaveOriginal(string source, string path)
    {
        var file = new FileInfo(path);
        if (!string.Equals(file.Extension, ".csv", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("Choose a .csv file exported from Cronometer.");
        }

        if (file.Length == 0 || file.Length > MaxBytes)
        {
            throw new InvalidDataException(file.Length == 0 ? "This file is empty." : "This file is too large to be a Cronometer export.");
        }

        string hash;
        using (var stream = file.OpenRead())
        {
            hash = Convert.ToHexString(SHA256.HashData(stream));
        }

        using var connection = _database.Open();
        var earlier = connection.QuerySingleOrDefault<(string StoredName, string ImportedAt)>(
            "SELECT stored_name, imported_at FROM imports WHERE sha256 = @hash;", new { hash });
        if (earlier != default)
        {
            return new ImportResult(earlier.StoredName, DateTime.Parse(earlier.ImportedAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind));
        }

        Directory.CreateDirectory(ImportsFolder);
        var now = DateTime.Now;
        var storedName = $"{source}-{now:yyyyMMdd-HHmmssfff}-{file.Name}";
        var target = Path.Combine(ImportsFolder, storedName);
        File.Copy(file.FullName, target, overwrite: false);

        try
        {
            connection.Execute(
                """
                INSERT INTO imports (source, original_name, stored_name, sha256, imported_at)
                VALUES (@source, @originalName, @storedName, @hash, @now);
                """,
                new { source, originalName = file.Name, storedName, hash, now = now.ToString("o", CultureInfo.InvariantCulture) });
        }
        catch (SqliteException)
        {
            // Not recorded, so don't keep an untracked copy either.
            File.Delete(target);
            throw;
        }

        return new ImportResult(storedName, null);
    }
}

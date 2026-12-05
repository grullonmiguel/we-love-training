using Dapper;
using Microsoft.Data.Sqlite;
using WeLoveTraining.Services;

namespace WeLoveTraining.Tests;

public class DatabaseTests
{
    private static string NewFile(string sql)
    {
        var path = Path.Combine(Path.GetTempPath(), $"wlt-test-{Guid.NewGuid():N}.db");
        using var connection = new SqliteConnection($"Data Source={path};Pooling=False");
        connection.Open();
        connection.Execute(sql);
        return path;
    }

    [Fact]
    public void CheckBackup_accepts_a_backup_and_refuses_other_files()
    {
        var good = NewFile("CREATE TABLE check_ins (id INTEGER); PRAGMA user_version = 1;");
        var noTable = NewFile("CREATE TABLE other (id INTEGER); PRAGMA user_version = 1;");
        var newer = NewFile("CREATE TABLE check_ins (id INTEGER); PRAGMA user_version = 99;");
        var notSqlite = Path.GetTempFileName();
        File.WriteAllText(notSqlite, "not a database");

        Assert.Null(Database.CheckBackup(good));
        Assert.Contains("isn't a We Love Training backup", Database.CheckBackup(noTable));
        Assert.Contains("newer version", Database.CheckBackup(newer));
        Assert.Contains("isn't a We Love Training backup", Database.CheckBackup(notSqlite));

        foreach (var file in new[] { good, noTable, newer, notSqlite })
        {
            File.Delete(file);
        }
    }
}

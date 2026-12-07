using Dapper;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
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
    public void Weekly_answers_move_to_the_log_and_week_types_become_a_length()
    {
        var path = NewFile(
            """
            CREATE TABLE check_ins (id INTEGER PRIMARY KEY, week_start TEXT);
            CREATE TABLE check_in_answers (check_in_id INTEGER, question_key TEXT, value TEXT);
            CREATE TABLE hevy_exercise_templates (id TEXT);
            CREATE TABLE routine_periods (id INTEGER PRIMARY KEY, name TEXT, starts_on TEXT, week_types TEXT NOT NULL);
            INSERT INTO routine_periods VALUES (1, 'Program', '2026-11-02', 'Intro, Carga, CHOQUE'), (2, 'Open', '2027-01-04', ' ');
            INSERT INTO check_ins VALUES (1, '2026-11-30');
            INSERT INTO check_in_answers VALUES (1, 'body_weight', '146.5'), (1, 'water', '2'), (1, 'waist', NULL), (1, 'energy', '4');
            PRAGMA user_version = 5;
            """);

        using (var connection = new Database(NullLogger<Database>.Instance, path).Open())
        {
            Assert.Equal(
                [("body_weight", "2026-11-30", "146.5"), ("water", "2026-11-30", "8")],
                connection.Query<(string, string, string)>("SELECT key, measured_on, value FROM measurements ORDER BY key;"));
            Assert.Equal([3L, 0L], connection.Query<long>("SELECT weeks FROM routine_periods ORDER BY id;")); // one week per old week type
        }

        SqliteConnection.ClearAllPools();
        File.Delete(path);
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

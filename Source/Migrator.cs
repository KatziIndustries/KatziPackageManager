using Microsoft.Data.Sqlite;

namespace Katzi.PackageManager;

internal static class Migrator
{
    /// <summary>Makes packages.url nullable in every .db file under root.</summary>
    public static void MigrateAll(string root)
    {
        foreach (var path in Directory.EnumerateFiles(root, "*.db", SearchOption.AllDirectories))
        {
            try
            {
                Console.WriteLine($"{path}: {(Migrate(path) ? "migrated" : "skipped")}");
            }
            catch (Exception e) when (e is SqliteException or IOException or UnauthorizedAccessException)
            {
                Console.WriteLine($"{path}: FAILED - {e.Message}");
            }
        }
    }

    /// <summary>Migrates one database. Returns false if there was nothing to change.</summary>
    public static bool Migrate(string path)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadWrite,
            Pooling = false // release the file as soon as we're done
        }.ToString();

        // Disposing the connection rolls back any uncommitted transaction
        using var con = new SqliteConnection(connectionString);
        con.Open();

        var needed = Convert.ToInt64(Scalar(con,
            "SELECT COUNT(*) FROM pragma_table_info('packages') WHERE name = 'url' AND \"notnull\" = 1"));
        if (needed == 0)
            return false;

        File.Copy(path, path + ".bak", overwrite: true);

        Scalar(con, "PRAGMA foreign_keys = OFF"); // must run outside a transaction
        Scalar(con, "BEGIN IMMEDIATE");

        var seq = Scalar(con, "SELECT seq FROM sqlite_sequence WHERE name = 'packages'");

        Scalar(con, @"
            CREATE TABLE packages_new (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                name TEXT NOT NULL UNIQUE,
                description TEXT NOT NULL,
                version TEXT NOT NULL,
                url TEXT,
                type INTEGER NOT NULL
            );
            INSERT INTO packages_new (id, name, description, version, url, type)
                SELECT id, name, description, version, url, type FROM packages;
            DROP TABLE packages;
            ALTER TABLE packages_new RENAME TO packages;");

        if (seq is long last) // keep AUTOINCREMENT from reusing deleted ids
        {
            Scalar(con, "DELETE FROM sqlite_sequence WHERE name = 'packages'");
            Scalar(con, $"INSERT INTO sqlite_sequence (name, seq) VALUES ('packages', {last})");
        }

        Scalar(con, "COMMIT");
        return true;
    }

    private static object? Scalar(SqliteConnection con, string sql)
    {
        using var cmd = con.CreateCommand();
        cmd.CommandText = sql;
        return cmd.ExecuteScalar();
    }
}

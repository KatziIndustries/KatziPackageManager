using Microsoft.Data.Sqlite;

public static class PackageDatabase
{
    public static string DatabasePath => Path.Combine(Program.DataPath, "packages.db");
    private static readonly SqliteConnection _connection;

    public static List<Package> Packages => GetPackages();

    static PackageDatabase()
    {
        _connection = new($"Data Source={DatabasePath}");
        _connection.Open();

        using var command = _connection.CreateCommand();
        command.CommandText =
        """
        CREATE TABLE IF NOT EXISTS packages (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            name TEXT NOT NULL UNIQUE,
            description TEXT NOT NULL,
            version TEXT NOT NULL,
            url TEXT NOT NULL,
            type INTEGER NOT NULL
        );
        
        CREATE TABLE IF NOT EXISTS package_dependencies (
            package_id INTEGER REFERENCES packages(id),
            dependency TEXT NOT NULL
        );
        """;

        command.ExecuteNonQuery();
    }

    public static Package? GetPackage(string packageName)
    {
        long id = -1;
        {
            using var command = _connection.CreateCommand();

            command.CommandText =
            """
            SELECT id FROM packages WHERE name = $packageName;
            """;

            command.Parameters.AddWithValue("$packageName", packageName);

            using (var reader = command.ExecuteReader())
            {
                if (reader.Read())
                    id = reader.GetInt64(0);
            }

            if (id == -1)
                return null;
        }

        List<string> dependencies = GetPackageDependencies(id);

        Package? package = null;
        {
            using var command = _connection.CreateCommand();

            command.CommandText =
            """
            SELECT * FROM packages WHERE name = $packageName;
            """;

            command.Parameters.AddWithValue("$packageName", packageName);

            using (var reader = command.ExecuteReader())
            {
                if (reader.Read())
                {
                    package = new()
                    {
                        Id = reader.GetInt64(0),
                        Name = reader.GetString(1),
                        Description = reader.GetString(2),
                        Version = reader.GetString(3),
                        Url = reader.GetString(4),
                        Type = reader.GetInt64(5),
                        Dependencies = [.. dependencies]
                    };
                }
            }
        }

        return package;
    }

    public static long AddPackage(Package package)
    {
        using var command = _connection.CreateCommand();

        command.CommandText =
        """
        INSERT INTO packages (name, description, version, url, type)
        VALUES ($name, $description, $version, $url, $type)
        RETURNING id;
        """;

        command.Parameters.AddWithValue("$name", package.Name);
        command.Parameters.AddWithValue("$description", package.Description);
        command.Parameters.AddWithValue("$version", package.Version);
        command.Parameters.AddWithValue("$url", package.Url);
        command.Parameters.AddWithValue("$type", package.Type);

        long packageId = -1;
        try
        {
            packageId = (long)command.ExecuteScalar()!;
        }
        catch (SqliteException)
        {
            PrettyPrinter.Print(ErrorLevel.Error, $"Failed to add package (Name: {package.Name}, Version: {package.Version}), package already exists");
            return packageId;
        }

        SetDependencies(packageId, package.Dependencies);

        return packageId;
    }

    public static void RemovePackage(Package package)
    {
        {
            using var command = _connection.CreateCommand();

            command.CommandText =
            """
            DELETE FROM package_dependencies
            WHERE package_id = $packageId;
            """;

            command.Parameters.AddWithValue("$packageId", package.Id);
            command.ExecuteNonQuery();
        }

        {
            using var command = _connection.CreateCommand();

            command.CommandText =
            """
            DELETE FROM packages
            WHERE id = $packageId;
            """;

            command.Parameters.AddWithValue("$packageId", package.Id);
            command.ExecuteNonQuery();
        }
    }

    private static void SetDependencies(long packageId, string[] dependencies)
    {
        using var transaction = _connection.BeginTransaction();

        var command = _connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "INSERT INTO package_dependencies (package_id, dependency) VALUES ($packageId, $dependency)";

        var packageParam = command.Parameters.Add("$packageId", SqliteType.Integer);
        var dependencyParam = command.Parameters.Add("$dependency", SqliteType.Text);

        foreach (string dependency in dependencies)
        {
            packageParam.Value = packageId;
            dependencyParam.Value = dependency;
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    public static List<string> GetPackageDependencies(long id)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = "SELECT dependency FROM package_dependencies WHERE package_id = $id";
        command.Parameters.AddWithValue("$id", id);

        List<string> dependencies = [];

        using var reader = command.ExecuteReader();

        while (reader.Read())
            dependencies.Add(reader.GetString(0));

        return dependencies;
    }

    public static List<Package> GetPackages()
    {
        using var command = _connection.CreateCommand();

        command.CommandText =
        """
        SELECT * FROM packages;
        """;

        List<Package> packages = [];

        var reader = command.ExecuteReader();
        if (reader.Read())
        {
            packages.Add(new()
            {
                Id = reader.GetInt64(0),
                Name = reader.GetString(1),
                Description = reader.GetString(2),
                Version = reader.GetString(3),
                Url = reader.GetString(4),
                Type = reader.GetInt64(5),
                Dependencies = [],
            });
        }

        foreach (Package package in packages)
        {
            package.Dependencies = [.. GetPackageDependencies(package.Id)];
        }

        return packages;
    }

    public static void Close()
    {
        _connection.Close();
    }
}

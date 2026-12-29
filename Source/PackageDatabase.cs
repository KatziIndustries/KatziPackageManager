using Microsoft.Data.Sqlite;

namespace Katzi.PackageManager;

public class PackageDatabase : IDisposable
{
    public readonly string DatabaseDir;
    public readonly string DatabasePath;

    private SqliteConnection? _connection;

    public List<Package> Packages => GetPackages();

    public PackageDatabase(string databaseDir)
    {
        DatabaseDir = databaseDir;
        DatabasePath = Path.Combine(DatabaseDir, "packages.db");

        TryInitDatabase();
    }

    private bool TryInitDatabase()
    {
        try
        {
            if (!Directory.Exists(DatabaseDir))
                Directory.CreateDirectory(DatabaseDir);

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
                url TEXT,
                type INTEGER NOT NULL
            );
            
            CREATE TABLE IF NOT EXISTS package_dependencies (
                package_id INTEGER REFERENCES packages(id),
                dependency TEXT NOT NULL
            );
            
            CREATE TABLE IF NOT EXISTS package_files (
                package_id INTEGER REFERENCES packages(id),
                file TEXT NOT NULL
            );
            """;

            command.ExecuteNonQuery();

            Migrator.Migrate(DatabasePath);

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public Package? GetPackage(string packageName)
    {
        if (_connection == null)
            if (!TryInitDatabase())
                return null;

        long id = -1;
        {
            using var command = _connection!.CreateCommand();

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
        List<string> files = GetPackageFiles(id);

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
                        Url = reader.IsDBNull(4) ? null : reader.GetString(4),
                        Type = reader.GetInt64(5),
                        Dependencies = [.. dependencies],
                        Files = [.. files],
                    };
                }
            }
        }

        return package;
    }

    public long AddPackage(Package package)
    {
        if (_connection == null)
            if (!TryInitDatabase())
                return -1;

        using var command = _connection!.CreateCommand();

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
            Logger.Print(ErrorLevel.Error, $"Failed to add package (Name: {package.Name}, Version: {package.Version}), package already exists");
            return packageId;
        }

        SetDependencies(packageId, package.Dependencies);
        SetFiles(packageId, package.Files);

        return packageId;
    }

    public long AddOrUpdatePackage(Package package)
    {
        if (_connection == null)
            if (!TryInitDatabase())
                return -1;

        using var transaction = _connection!.BeginTransaction();
        using var command = _connection.CreateCommand();
        command.Transaction = transaction;

        command.CommandText =
        """
        INSERT INTO packages (name, description, version, url, type)
        VALUES ($name, $description, $version, $url, $type)
        ON CONFLICT(name) DO UPDATE SET
            description = excluded.description,
            version     = excluded.version,
            url         = excluded.url,
            type        = excluded.type
        RETURNING id;
        """;

        command.Parameters.AddWithValue("$name", package.Name);
        command.Parameters.AddWithValue("$description", package.Description);
        command.Parameters.AddWithValue("$version", package.Version);
        command.Parameters.AddWithValue("$url", package.Url);
        command.Parameters.AddWithValue("$type", package.Type);

        long packageId;
        try
        {
            packageId = (long)command.ExecuteScalar()!;

            SetDependencies(packageId, package.Dependencies, transaction);
            SetFiles(packageId, package.Files, transaction);

            transaction.Commit();
        }
        catch (SqliteException ex)
        {
            transaction.Rollback();
            Logger.Print(ErrorLevel.Error, $"Failed to add or update package (Name: {package.Name}, Version: {package.Version}): {ex.Message}");
            return -1;
        }

        return packageId;
    }

    public void RemovePackage(Package package)
    {
        if (_connection == null)
            if (!TryInitDatabase())
                return;

        if (package.Id == 0)
            package = GetPackage(package.Name) ?? throw new Exception("Failed to remove package from database; failed to get package");

        {
            using var command = _connection!.CreateCommand();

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
            DELETE FROM package_files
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

    private void SetDependencies(long packageId, string[] dependencies, SqliteTransaction? existingTransaction = null)
    {
        if (_connection == null)
            if (!TryInitDatabase())
                return;

        bool ownsTransaction = existingTransaction == null;
        var transaction = existingTransaction ?? _connection!.BeginTransaction();

        try
        {
            using (var delete = _connection!.CreateCommand())
            {
                delete.Transaction = transaction;
                delete.CommandText = "DELETE FROM package_dependencies WHERE package_id = $packageId";
                delete.Parameters.AddWithValue("$packageId", packageId);
                delete.ExecuteNonQuery();
            }

            using var command = _connection.CreateCommand();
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

            if (ownsTransaction)
                transaction.Commit();
        }
        catch
        {
            if (ownsTransaction)
                transaction.Rollback();
            throw;
        }
        finally
        {
            if (ownsTransaction)
                transaction.Dispose();
        }
    }

    private void SetFiles(long packageId, string[] files, SqliteTransaction? existingTransaction = null)
    {
        if (_connection == null)
            if (!TryInitDatabase())
                return;

        bool ownsTransaction = existingTransaction == null;
        var transaction = existingTransaction ?? _connection!.BeginTransaction();

        try
        {
            using (var delete = _connection!.CreateCommand())
            {
                delete.Transaction = transaction;
                delete.CommandText = "DELETE FROM package_files WHERE package_id = $packageId";
                delete.Parameters.AddWithValue("$packageId", packageId);
                delete.ExecuteNonQuery();
            }

            using var command = _connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "INSERT INTO package_files (package_id, file) VALUES ($packageId, $file)";

            var packageParam = command.Parameters.Add("$packageId", SqliteType.Integer);
            var fileParam = command.Parameters.Add("$file", SqliteType.Text);

            foreach (string file in files)
            {
                packageParam.Value = packageId;
                fileParam.Value = file;
                command.ExecuteNonQuery();
            }

            if (ownsTransaction)
                transaction.Commit();
        }
        catch
        {
            if (ownsTransaction)
                transaction.Rollback();
            throw;
        }
        finally
        {
            if (ownsTransaction)
                transaction.Dispose();
        }
    }

    public List<string> GetPackageDependencies(long id)
    {
        if (_connection == null)
            if (!TryInitDatabase())
                return [];

        using var command = _connection!.CreateCommand();
        command.CommandText = "SELECT dependency FROM package_dependencies WHERE package_id = $id";
        command.Parameters.AddWithValue("$id", id);

        List<string> dependencies = [];

        using var reader = command.ExecuteReader();

        while (reader.Read())
            dependencies.Add(reader.GetString(0));

        return dependencies;
    }

    public List<string> GetPackageFiles(long id)
    {
        if (_connection == null)
            if (!TryInitDatabase())
                return [];

        using var command = _connection!.CreateCommand();
        command.CommandText = "SELECT file FROM package_files WHERE package_id = $id";
        command.Parameters.AddWithValue("$id", id);

        List<string> files = [];

        using var reader = command.ExecuteReader();

        while (reader.Read())
            files.Add(reader.GetString(0));

        return files;
    }

    public List<string> GetPackageDependants(Package package)
    {
        if (_connection == null)
            if (!TryInitDatabase())
                return [];

        using var command = _connection!.CreateCommand();
        command.CommandText =
        """
        WITH RECURSIVE dependents(id) AS (
            SELECT d.package_id
            FROM package_dependencies d
            WHERE d.dependency = $name
        
            UNION
        
            SELECT d.package_id
            FROM package_dependencies d
            JOIN packages p ON p.name = d.dependency
            JOIN dependents dep ON dep.id = p.id
        )
        SELECT p.id, p.name, p.description, p.version, p.url, p.type
        FROM packages p
        JOIN dependents ON dependents.id = p.id;
        """;

        command.Parameters.AddWithValue("$name", package.Name);

        List<string> dependants = [];
        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            dependants.Add(reader.GetString(1));
        }

        return dependants;
    }

    public List<Package> GetPackages()
    {
        if (_connection == null)
            if (!TryInitDatabase())
                return [];

        using var command = _connection!.CreateCommand();

        command.CommandText =
        """
        SELECT * FROM packages;
        """;

        List<Package> packages = [];

        var reader = command.ExecuteReader();
        while (reader.Read())
        {
            long id = reader.GetInt64(0);

            List<string> dependencies = GetPackageDependencies(id);
            List<string> files = GetPackageFiles(id);

            packages.Add(new()
            {
                Id = id,
                Name = reader.GetString(1),
                Description = reader.GetString(2),
                Version = reader.GetString(3),
                Url = reader.GetString(4),
                Type = reader.GetInt64(5),
                Dependencies = [.. dependencies],
                Files = [.. files]
            });
        }

        return packages;
    }

    public bool PackageExists(string name)
    {
        if (_connection == null)
            if (!TryInitDatabase())
                return false;

        using var command = _connection!.CreateCommand();
        command.CommandText = "SELECT EXISTS(SELECT 1 FROM packages WHERE name = $name);";
        command.Parameters.AddWithValue("$name", name);

        return Convert.ToInt64(command.ExecuteScalar()) == 1;
    }

    public void Dispose()
    {
        _connection?.Close();
    }
}

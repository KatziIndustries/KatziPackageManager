namespace Katzi.PackageManager.Commands;

public struct UninstallCommand(string packageName, bool force = false, bool dependencies = false, string prefix = "") : ICommand
{
    public event EventHandler<CommandLog>? Logs;

    public readonly string PackageName = packageName;
    private readonly string _prefix = prefix;
    private readonly bool _force = force;
    private readonly bool _dependencies = dependencies;

    public CommandResult Execute(PackageDatabase database)
    {
        Package? package = database.GetPackage(PackageName);

        if (package == null)
            return new CommandResult(false, $"Failed to find package '{PackageName}'");

        if (!_force)
        {
            List<string> dependants = database.GetPackageDependants(package);

            if (dependants.Count > 0)
            {
                string lol = $"Unable to remove package '{package.Name}' as the following packages depend on it:";

                foreach (string dependant in dependants)
                    lol += $"\n{_prefix}  - {dependant}";

                return new CommandResult(false, _prefix + lol);
            }
        }

        if (!Environment.IsPrivilegedProcess)
        {
            return new CommandResult(false, _prefix + "Uninstalling a package requires root privileges");
        }

        Logs?.Invoke(this, new(ErrorLevel.Info, _prefix + $"Uninstalling '{PackageName}'"));

        if (package.Files.Length > 0)
        {
            Logs?.Invoke(this, new(ErrorLevel.Info, _prefix + "Deleting files:"));
            foreach (var file in package.Files)
            {
                try
                {
                    Logs?.Invoke(this, new(ErrorLevel.Info, _prefix + $"  - {file}"));

                    if (File.Exists(file))
                        File.Delete(file);
                }
                catch (Exception ex)
                {
                    Logs?.Invoke(this, new(ErrorLevel.Warning, $"Failed to delete file: {file}"));
                    Logs?.Invoke(this, new(ErrorLevel.Warning, ex.Message));
                }
            }
        }

        database.RemovePackage(package);

        if (_dependencies && package.Dependencies.Length > 0)
        {
            Logs?.Invoke(this, new(ErrorLevel.Info, "Trying to uninstall dependencies:"));

            foreach (string dependency in package.Dependencies)
            {
                UninstallCommand uninstallCommand = new(dependency, _force, true, _prefix + "  | ");
                CommandResult uninstallResult = uninstallCommand.Execute(database);

                if (!uninstallResult.Ok)
                {
                    Logs?.Invoke(this, new(ErrorLevel.Error, uninstallResult.Description));
                }
            }
        }

        return new CommandResult(true, "Uninstalled package");
    }
}

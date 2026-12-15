using KatziPackageManager.Commands;

public struct UninstallCommand(string packageName, bool force = false, string prefix = "") : ICommand
{
    public readonly string PackageName = packageName;
    private readonly string _prefix = prefix;
    private readonly bool _force = force;

    public CommandResult Execute()
    {
        Package? package = PackageDatabase.GetPackage(PackageName);

        if (package == null)
            return new CommandResult(false, $"Failed to find package '{PackageName}'");

        if (!_force)
        {
            List<string> dependants = PackageDatabase.GetPackageDependants(package);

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

        PrettyPrinter.Print(ErrorLevel.Info, _prefix + $"Uninstalling '{PackageName}'");

        if (package.Files.Length > 0)
        {
            PrettyPrinter.Print(ErrorLevel.Info, _prefix + "Deleting files:");
            foreach (var file in package.Files)
            {
                try
                {
                    PrettyPrinter.Print(ErrorLevel.Info, _prefix + $"  - {file}");

                    if (File.Exists(file))
                        File.Delete(file);
                }
                catch (Exception ex)
                {
                    PrettyPrinter.Print(ErrorLevel.Warning, $"Failed to delete file: {file}");
                    PrettyPrinter.Print(ErrorLevel.Warning, ex.Message);
                }
            }
        }

        PackageDatabase.RemovePackage(package);

        return new CommandResult(true, "Uninstalled package");
    }
}

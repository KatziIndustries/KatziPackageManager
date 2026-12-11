using KatziPackageManager.Commands;

public struct UninstallCommand(string packageName, string prefix = "") : ICommand
{
    public readonly string PackageName = packageName;
    private readonly string _prefix = prefix;

    public CommandResult Execute()
    {
        Package? package = PackageDatabase.GetPackage(PackageName);

        if (package == null)
            return new CommandResult(false, $"Failed to find package '{PackageName}'");

        if (!Environment.IsPrivilegedProcess)
        {
            return new CommandResult(false, _prefix + "Uninstalling a package requires root privileges");
        }

        PrettyPrinter.Print(ErrorLevel.Info, $"Uninstalling '{PackageName}'");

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

        PackageDatabase.RemovePackage(package);

        return new CommandResult(true, "Uninstalled package");
    }
}

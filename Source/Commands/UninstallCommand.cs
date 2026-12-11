using KatziPackageManager.Commands;

public struct UninstallCommand(string packageName) : ICommand
{
    public readonly string PackageName = packageName;

    public CommandResult Execute()
    {
        Package? package = PackageDatabase.GetPackage(PackageName);

        if (package == null)
            return new CommandResult(false, $"Failed to find package '{PackageName}'");

        if (!Environment.IsPrivilegedProcess)
        {
            return new CommandResult(false, "Uninstalling a package requires root privileges");
        }

        PrettyPrinter.Print(ErrorLevel.Info, $"Uninstalling '{PackageName}'");

        PrettyPrinter.Print(ErrorLevel.Info, "Deleting files:");
        foreach (var file in package.Files)
        {
            try
            {
                PrettyPrinter.Print(ErrorLevel.Info, $" - {file}");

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

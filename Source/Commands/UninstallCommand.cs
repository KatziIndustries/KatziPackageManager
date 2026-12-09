using KatziPackageManager.Commands;

public struct UninstallCommand(string packageName) : ICommand
{
    public bool Ok { get; private set; } = false;

    public readonly string PackageName = packageName;

    public void Execute()
    {
        Package? package = PackageDatabase.GetPackage(PackageName);

        if (package == null)
            return;

        if (!Environment.IsPrivilegedProcess)
        {
            PrettyPrinter.Print(ErrorLevel.Error, "Uninstalling a package requires root privileges");
            return;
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

        Ok = true;
    }
}

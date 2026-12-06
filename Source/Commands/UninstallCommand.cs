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

        PackageDatabase.RemovePackage(package);

        Ok = true;
    }
}

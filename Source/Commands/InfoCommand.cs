namespace KatziPackageManager.Commands;

public struct InfoCommand(string packageName) : ICommand
{
    public readonly string PackageName = packageName;

    public bool Ok { get; private set; } = false;

    public void Execute()
    {
        Package? package = PackageDatabase.GetPackage(PackageName);

        if (package == null)
            return;

        PrettyPrinter.Print(ErrorLevel.Info, $"{package.Name}:");
        PrettyPrinter.Print(ErrorLevel.Info, $" Version: {package.Version}");
        PrettyPrinter.Print(ErrorLevel.Info, $" Description: {package.Description}");
        PrettyPrinter.Print(ErrorLevel.Info, $" Type: {(Katzi.Package.KatziPackageType)package.Type}");
        PrettyPrinter.Print(ErrorLevel.Info, $" Url: {package.Url}");

        if (package.Dependencies.Length > 0)
        {
            PrettyPrinter.Print(ErrorLevel.Info, " Dependencies:");
            foreach (string dependency in package.Dependencies)
                PrettyPrinter.Print(ErrorLevel.Info, $" - {dependency}");
        }
        else PrettyPrinter.Print(ErrorLevel.Info, "Package has no dependencies");

        Ok = true;
    }
}

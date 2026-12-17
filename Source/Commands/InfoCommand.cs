using Katzi.Package;

namespace KatziPackageManager.Commands;

public struct InfoCommand(string packageName, bool kur, HttpClient? client = null) : ICommand
{
    public readonly string PackageName = packageName;

    private readonly HttpClient? _client = client;

    public Metadata? Metadata { get; private set; }

    public CommandResult Execute()
    {
        if (!kur)
        {
            Package? package = PackageDatabase.GetPackage(PackageName);

            if (package == null)
                return new CommandResult(false, $"Failed to find package '{PackageName}'");

            PrettyPrinter.Print(ErrorLevel.Info, $"{package.Name} {package.Version}:");
            PrettyPrinter.Print(ErrorLevel.Info, $" Description: {package.Description}");
            PrettyPrinter.Print(ErrorLevel.Info, $" Type: {(Katzi.Package.PackageType)package.Type}");
            PrettyPrinter.Print(ErrorLevel.Info, $" Url: {package.Url}");

            if (package.Dependencies.Length > 0)
            {
                PrettyPrinter.Print(ErrorLevel.Info, " Dependencies:");
                foreach (string dependency in package.Dependencies)
                    PrettyPrinter.Print(ErrorLevel.Info, $" - {dependency}");
            }
            else PrettyPrinter.Print(ErrorLevel.Info, "Package has no dependencies");

            if (package.Files.Length > 0)
            {
                PrettyPrinter.Print(ErrorLevel.Info, " Files:");
                foreach (string file in package.Files)
                    PrettyPrinter.Print(ErrorLevel.Info, $" - {file}");
            }
            else PrettyPrinter.Print(ErrorLevel.Info, "Package has no associated files");

            return new CommandResult(true, "");
        }
        else
        {
            QueryCommand query = new(PackageName);
            query.Execute();

            if (query.PackageNameFull == null)
                return new CommandResult(false, $"Failed to find package '{PackageName}' with architecture '{Util.GetArchitectureString()}'");

            HttpClient client;

            if (_client != null)
                client = _client;
            else
                client = new();

            HttpResponseMessage response = client.GetAsync($"https://kur.katzi.org/api/metadata/{query.PackageNameFull}").Result;

            Metadata = new(response.Content.ReadAsStringAsync().Result);

            return new CommandResult(true, Util.MetadataToString(Metadata));
        }
    }
}

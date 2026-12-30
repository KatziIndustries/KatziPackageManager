using Katzi.Package;

namespace Katzi.PackageManager.Commands;

public struct InfoCommand(string packageName, bool kur, HttpClient? client = null) : ICommand
{
    public event EventHandler<CommandLog>? Logs;

    public readonly string PackageName = packageName;

    private readonly HttpClient? _client = client;

    public Metadata? Metadata { get; private set; }

    public CommandResult Execute(PackageDatabase database)
    {
        if (!kur)
        {
            Package? package = database.GetPackage(PackageName);

            if (package == null)
                return new CommandResult(false, $"Failed to find package '{PackageName}'");

            Logger.Print(ErrorLevel.Info, $"{package.Name} {package.Version}:");
            Logger.Print(ErrorLevel.Info, $" Description: {package.Description}");
            Logger.Print(ErrorLevel.Info, $" Type: {(PackageType)package.Type}");
            Logger.Print(ErrorLevel.Info, $" Url: {package.Url}");

            if (package.Dependencies.Length > 0)
            {
                Logger.Print(ErrorLevel.Info, " Dependencies:");
                foreach (string dependency in package.Dependencies)
                    Logger.Print(ErrorLevel.Info, $" - {dependency}");
            }
            else Logger.Print(ErrorLevel.Info, "Package has no dependencies");

            if (package.Files.Length > 0)
            {
                Logger.Print(ErrorLevel.Info, " Files:");
                foreach (string file in package.Files)
                    Logger.Print(ErrorLevel.Info, $" - {file}");
            }
            else Logger.Print(ErrorLevel.Info, "Package has no associated files");

            return new CommandResult(true, "");
        }
        else
        {
            QueryCommand query = new(PackageName);
            query.Execute(database);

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

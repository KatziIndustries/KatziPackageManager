using Katzi.Package;

namespace Katzi.PackageManager.Commands;

public struct InfoCommand(string packageName, bool kur, HttpClient? client = null) : ICommand
{
    public readonly string PackageName = packageName;

    private readonly HttpClient? _client = client;

    public Metadata? Metadata { get; private set; }

    public CommandResult Execute(PackageDatabase database, Action<CommandLog>? log = null)
    {
        if (!kur)
        {
            Package? package = database.GetPackage(PackageName);

            if (package == null)
                return new CommandResult(false, $"Failed to find package '{PackageName}'");

            log?.Invoke(new(ErrorLevel.Info, $"{package.Name} {package.Version}:"));
            log?.Invoke(new(ErrorLevel.Info, $" Description: {package.Description}"));
            log?.Invoke(new(ErrorLevel.Info, $" Type: {(PackageType)package.Type}"));
            log?.Invoke(new(ErrorLevel.Info, $" Url: {package.Url}"));

            if (package.Dependencies.Length > 0)
            {
                log?.Invoke(new(ErrorLevel.Info, " Dependencies:"));
                foreach (string dependency in package.Dependencies)
                    log?.Invoke(new(ErrorLevel.Info, $" - {dependency}"));
            }
            else log?.Invoke(new(ErrorLevel.Info, "Package has no dependencies"));

            if (package.Files.Length > 0)
            {
                log?.Invoke(new(ErrorLevel.Info, " Files:"));
                foreach (string file in package.Files)
                    log?.Invoke(new(ErrorLevel.Info, $" - {file}"));
            }
            else log?.Invoke(new(ErrorLevel.Info, "Package has no associated files"));

            return new CommandResult(true, "");
        }
        else
        {
            QueryCommand query = new(PackageName);
            query.Execute(database, log);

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

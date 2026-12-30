using System.Net;

namespace Katzi.PackageManager.Commands;

public struct GetCommand(string packageName, string? outputDir = null) : ICommand
{
    public event EventHandler<CommandLog>? Logs;

    public string PackageName = packageName;
    public readonly string? OutputDir = outputDir;

    public Stream? File { get; private set; }
    public HttpStatusCode StatusCode { get; private set; }

    public CommandResult Execute(PackageDatabase database)
    {
        HttpClient client = new();
        HttpResponseMessage? response = null;

        if (PackageName.LastIndexOf('-') > 0)
            PackageName = PackageName[0..PackageName.LastIndexOf('-')];

        string[] packages = [.. client.GetAsync("https://kur.katzi.org/api/list").Result.Content.ReadAsStringAsync().Result.Split('\n').Where(s => s != string.Empty)];

        if (!packages.Contains(PackageName))
            return new CommandResult(false, $"Package '{PackageName}' doesn't exist in the kur");

        try
        {
            QueryCommand query = new(PackageName);
            query.Execute(database);

            if (query.PackageNameFull == null)
                throw new Exception($"No package version available for {Util.GetArchitectureString()}");

            response = client.GetAsync($"https://kur.katzi.org/api/package/{query.PackageNameFull}").Result;
            PackageName = query.PackageNameFull;
        }
        catch (Exception ex)
        {
            return new CommandResult(false, $"Failed to get .kpg from the kur: {ex.Message}");
        }

        File = response.Content.ReadAsStream();
        StatusCode = response.StatusCode;

        return new CommandResult(true, "");
    }
}

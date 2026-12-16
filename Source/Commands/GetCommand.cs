using System.Net;
using KatziPackageManager.Commands;

public struct GetCommand(string packageName, string? outputDir = null) : ICommand
{
    public readonly string PackageName = packageName;
    public readonly string? OutputDir = outputDir;

    public Stream? File { get; private set; }
    public HttpStatusCode StatusCode { get; private set; }

    public CommandResult Execute()
    {
        HttpClient client = new();
        HttpResponseMessage? response = null;

        string[] packages = [.. client.GetAsync("https://kur.katzi.org/api/list").Result.Content.ReadAsStringAsync().Result.Split('\n').Where(s => s != string.Empty)];

        if (!packages.Contains(PackageName[0..PackageName.IndexOf('-')]))
            return new CommandResult(false, $"Package '{PackageName}' doesn't exist in the kur");

        try
        {
            response = client.GetAsync($"https://kur.katzi.org/api/package/{PackageName}").Result;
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

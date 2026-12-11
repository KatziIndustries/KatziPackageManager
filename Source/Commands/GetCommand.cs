using System.Net;
using KatziPackageManager.Commands;

public struct GetCommand(string packageName, string? outputDir = null) : ICommand
{
    public readonly string PackageName = packageName;
    public readonly string? OutputDir = outputDir;

    public Stream? File { get; private set; }
    public HttpStatusCode StatusCode { get; private set; }

    public bool Ok { get; private set; } = false;

    public void Execute()
    {
        HttpClient client = new();
        HttpResponseMessage response = null!;

        string[] packages = [.. client.GetAsync("https://kur.katzi.org/api/list").Result.Content.ReadAsStringAsync().Result.Split('\n').Where(s => s != string.Empty)];
        if (!packages.Contains(PackageName))
            return;

        try
        {
            response = client.GetAsync($"https://kur.katzi.org/package/{PackageName}/katzipackage").Result;
        }
        catch (Exception)
        {
            return;
        }

        File = response.Content.ReadAsStream();
        StatusCode = response.StatusCode;

        Ok = true;
    }
}

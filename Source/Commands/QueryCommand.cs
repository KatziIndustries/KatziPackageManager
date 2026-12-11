using System.Net;
using Katzi.Package;
using KatziPackageManager.Commands;

public struct QueryCommand(string packageName) : ICommand
{
    public readonly string PackageName = packageName;

    public HttpStatusCode StatusCode { get; private set; }
    public Metadata? Metadata { get; private set; }

    public CommandResult Execute()
    {
        HttpClient _client = new();
        HttpResponseMessage response = _client.GetAsync($"https://kur.katzi.org/api/package/{PackageName}").Result;

        StatusCode = response.StatusCode;

        if (response.StatusCode != HttpStatusCode.OK)
            return new CommandResult(false, $"Failed to query package info: {response.StatusCode}");

        string metadataString = response.Content.ReadAsStringAsync().Result;

        if (metadataString == string.Empty)
            return new CommandResult(false, "Failed to parse metadata");

        Metadata = new(metadataString);

        return new CommandResult(true, "");
    }
}

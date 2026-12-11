using System.Net;
using Katzi.Package;
using KatziPackageManager.Commands;

public struct QueryCommand(string packageName) : ICommand
{
    public bool Ok { get; private set; } = false;

    public readonly string PackageName = packageName;
    public HttpStatusCode StatusCode { get; private set; }

    public Metadata? Metadata { get; private set; }

    public void Execute()
    {
        HttpClient _client = new();
        HttpResponseMessage response = _client.GetAsync($"https://kur.katzi.org/api/package/{PackageName}").Result;

        StatusCode = response.StatusCode;

        if (response.StatusCode != HttpStatusCode.OK)
            return;

        string metadataString = response.Content.ReadAsStringAsync().Result;

        if (metadataString == string.Empty)
            return;

        Metadata = new(metadataString);

        Ok = true;
    }
}

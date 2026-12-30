using System.Net;

namespace Katzi.PackageManager.Commands;

public struct QueryCommand(string packageName, HttpClient? client = null) : ICommand
{
    public readonly string PackageName = packageName;
    private HttpClient _client = client ?? null!;

    public HttpStatusCode StatusCode { get; private set; }
    public string? PackageNameFull { get; private set; }

    public CommandResult Execute(PackageDatabase database, Action<CommandLog>? log = null)
    {
        if (_client == null)
            _client = new();

        string? architecture = Util.GetArchitectureString();
        if (architecture == null)
            return new CommandResult(false, "Unsupported Architecture");

        HttpResponseMessage response = _client.GetAsync($"https://kur.katzi.org/api/query/{PackageName}").Result;

        StatusCode = response.StatusCode;

        if (response.StatusCode != HttpStatusCode.OK)
            return new CommandResult(false, $"Failed to query package versions/architectures: {response.StatusCode}");

        string[] fulls = response.Content.ReadAsStringAsync().Result.Split('\n').Where(s => s != string.Empty).ToArray();

        if (fulls.Length == 0)
            return new CommandResult(false, $"Package '{PackageName} has no versions'");


        (string, string)? version = GetHighestVersionThatSupports(fulls, architecture);

        if (!version.HasValue)
            return new CommandResult(false, "No supported version found");

        PackageNameFull = $"{PackageName}-{version!.Value.Item1}:{version!.Value.Item2}";

        return new CommandResult(true, "");
    }

    private (string, string)? GetHighestVersionThatSupports(string[] versions, string architecture)
    {
        string highestSeenString = "";
        List<int>? highestSeen = null;

        string highestSeenArchitecture = "";

        foreach (string full in versions)
        {
            string versionString = full[0..full.LastIndexOf(':')];

            List<int> version = Util.ExtractVersion(versionString);
            List<string> architectures = full[(full.LastIndexOf(':') + 1)..full.Length].Split('|').ToList();

            if (architectures.Contains(architecture))
            {
                highestSeenArchitecture = architecture;
            }
            else if (architectures.Contains("noarch"))
            {
                highestSeenArchitecture = "noarch";
            }
            else
            {
                continue;
            }

            if (highestSeen == null)
            {
                highestSeenString = versionString;
                highestSeen = version;
            }
            else
                if (Util.VersionIsGreater(version, highestSeen!))
                {
                    highestSeenString = versionString;
                    highestSeen = version;
                }
        }

        return highestSeenString == string.Empty ? null : (highestSeenString, highestSeenArchitecture);
    }
}

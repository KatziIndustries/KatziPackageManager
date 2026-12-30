using System.Text.RegularExpressions;

namespace Katzi.PackageManager.Commands;

public struct ListCommand(bool kur = false, string? filter = null) : ICommand
{
    public event EventHandler<CommandLog>? Logs;

    public readonly bool Kur = kur;
    public List<string> Packages { get; private set; } = [];

    private readonly string? _filter = filter;

    public CommandResult Execute(PackageDatabase database)
    {
        if (!Kur)
        {
            List<string> packages = database.Packages.Select(s => s.Name).ToList();

            Packages = packages;
        }
        else
        {
            HttpClient client = new();
            HttpResponseMessage response = client.GetAsync("https://kur.katzi.org/api/list").Result;

            List<string> packages = response.Content.ReadAsStringAsync().Result.Split('\n').Where(s => s != string.Empty).ToList();

            if (_filter != null)
            {
                string filter = _filter;
                packages = [.. packages.Where(s => Regex.Matches(s, filter).Count > 0)];
            }

            Packages = packages;

            response.Dispose();
            client.Dispose();
        }

        return new CommandResult(true, "");
    }
}

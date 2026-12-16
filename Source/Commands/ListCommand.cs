using KatziPackageManager.Commands;

public struct ListCommand(bool local = false) : ICommand
{
    public readonly bool Local = local;
    public List<string> Packages { get; private set; } = [];

    public CommandResult Execute()
    {
        if (Local)
        {
            List<string> packages = PackageDatabase.Packages.Select(s => s.Name).ToList();

            Packages = packages;
        }
        else
        {
            HttpClient client = new();
            HttpResponseMessage response = client.GetAsync("https://kur.katzi.org/api/list").Result;

            List<string> packages = response.Content.ReadAsStringAsync().Result.Split('\n').Where(s => s != string.Empty).ToList();

            Packages = packages;

            response.Dispose();
            client.Dispose();
        }

        return new CommandResult(true, "");
    }
}

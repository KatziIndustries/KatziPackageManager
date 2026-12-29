namespace Katzi.PackageManager.Commands;

public struct ListCommand(bool kur = false) : ICommand
{
    public readonly bool Kur = kur;
    public List<string> Packages { get; private set; } = [];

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

            Packages = packages;

            response.Dispose();
            client.Dispose();
        }

        return new CommandResult(true, "");
    }
}

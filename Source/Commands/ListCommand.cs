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

            //PrettyPrinter.Print(ErrorLevel.Info, $"There are {packages.Count} locally installed packages:");
            //foreach (Package package in packages)
            //{
            //    PrettyPrinter.Print(ErrorLevel.Info, $" - {package.Name}");
            //}

            Packages = packages;
        }
        else
        {
            HttpClient client = new();
            HttpResponseMessage response = client.GetAsync("https://kur.katzi.org/api/list").Result;

            List<string> packages = response.Content.ReadAsStringAsync().Result.Split('\n').Where(s => s != string.Empty).ToList();

            //if (packages.Length > 0)
            //{
            //    PrettyPrinter.Print(ErrorLevel.Info, $"There are {packages.Length} available packages");
            //    foreach (string package in packages)
            //    {
            //        string? installedPackage = localPackages.FirstOrDefault(p => p.Name == package)?.Name;
            //        PrettyPrinter.Print(ErrorLevel.Info, $" - {package}" + (installedPackage != null ? " (Installed)" : ""));
            //    }
            //}

            Packages = packages;

            response.Dispose();
            client.Dispose();
        }

        return new CommandResult(true, "");
    }
}

using KatziPackageManager.Commands;

public struct ListCommand(bool local = false) : ICommand
{
    public bool Ok { get; } = true;

    public readonly bool Local = local;

    public void Execute()
    {
        if (Local)
        {
            List<Package> packages = PackageDatabase.Packages;

            PrettyPrinter.Print(ErrorLevel.Info, $"There are {packages.Count} locally installed packages:");
            foreach (Package package in packages)
            {
                PrettyPrinter.Print(ErrorLevel.Info, $" - {package.Name}");
            }
        }
        else
        {
            HttpClient client = new();
            HttpResponseMessage response = client.GetAsync("https://kur.katzi.org/api/list").Result;

            List<Package> localPackages = PackageDatabase.Packages;

            string[] packages = response.Content.ReadAsStringAsync().Result.Split('\n').Where(s => s != string.Empty).ToArray();
            if (packages.Length > 0)
            {
                PrettyPrinter.Print(ErrorLevel.Info, $"There are {packages.Length} available packages");
                foreach (string package in packages)
                {
                    string? installedPackage = localPackages.FirstOrDefault(p => p.Name == package)?.Name;
                    PrettyPrinter.Print(ErrorLevel.Info, $" - {package}" + (installedPackage != null ? " (Installed)" : ""));
                }
            }

            response.Dispose();
            client.Dispose();
        }
    }
}

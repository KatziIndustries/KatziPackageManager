using Katzi.Package;

namespace Katzi.PackageManager.Commands;

public readonly struct UpdateCommand : ICommand
{
    public CommandResult Execute(PackageDatabase database, Action<CommandLog>? log = null)
    {
        if (!Environment.IsPrivilegedProcess)
        {
            return new CommandResult(false, "Updating packages requires root privileges");
        }

        List<Package> packages = database.Packages;

        List<(Package, string)> packagesToUpdate = [];

        HttpClient client = new();
        foreach (Package package in packages)
        {
            InfoCommand infoCommand = new(package.Name, true, client);
            CommandResult info = infoCommand.Execute(database, log);

            if (!info.Ok)
            {
                log?.Invoke(new(ErrorLevel.Error, $"Failed to retrieve metadata for package {package.Name}"));
                continue;
            }

            Metadata metadata = infoCommand.Metadata!;

            List<int> localVersion = Util.ExtractVersion(package.Version);
            List<int> remoteVersion = Util.ExtractVersion(metadata.Version);

            if (Util.VersionIsGreater(remoteVersion, localVersion))
            {
                packagesToUpdate.Add((package, metadata.Version));
            }
        }

        if (packagesToUpdate.Count == 0)
            return new CommandResult(true, "All packages are up to date :P");

        foreach (var update in packagesToUpdate)
        {
            log?.Invoke(new(ErrorLevel.Info, $"Updating '{update.Item1.Name}' from {update.Item1.Version} to {update.Item2}"));
            InstallCommand installCommand = new(update.Item1.Name, false, true, "  | ");
            CommandResult result = installCommand.Execute(database, log);

            if (!result.Ok)
                return result;
            else
                log?.Invoke(new(ErrorLevel.Yay, result.Description));
        }

        return new CommandResult(true, "All packages updated!");
    }
}

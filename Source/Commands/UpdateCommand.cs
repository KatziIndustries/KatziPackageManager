namespace KatziPackageManager.Commands;

public readonly struct UpdateCommand() : ICommand
{
    public CommandResult Execute()
    {
        return new CommandResult(false, "Maintenance");

        //if (!Environment.IsPrivilegedProcess)
        //{
        //    return new CommandResult(false, "Updating packages requires root privileges");
        //}

        //List<Package> packages = PackageDatabase.Packages;

        //List<(Package, string)> packagesToUpdate = [];

        //HttpClient client = new();
        //foreach (Package package in packages)
        //{
        //    QueryCommand queryCommand = new(package.Name, client);
        //    queryCommand.Execute();

        //    if (queryCommand.Metadata == null)
        //    {
        //        PrettyPrinter.Print(ErrorLevel.Error, $"Failed to retrieve metadata for package {package.Name}");
        //        continue;
        //    }

        //    List<int> localVersion = Util.ExtractVersion(package.Version);
        //    List<int> remoteVersion = Util.ExtractVersion(queryCommand.Metadata.Version);

        //    if (Util.VersionIsGreater(remoteVersion, localVersion))
        //    {
        //        packagesToUpdate.Add((package, queryCommand.Metadata.Version));
        //    }
        //}

        //if (packagesToUpdate.Count == 0)
        //    return new CommandResult(true, "All packages are up to date :P");

        //foreach (var update in packagesToUpdate)
        //{
        //    PrettyPrinter.Print(ErrorLevel.Info, $"Updating '{update.Item1.Name}' from {update.Item1.Version} to {update.Item2}");
        //    InstallCommand installCommand = new(update.Item1.Name, false, true, "  | ");
        //    CommandResult result = installCommand.Execute();

        //    if (!result.Ok)
        //        return result;
        //    else
        //        PrettyPrinter.Print(ErrorLevel.Yay, result.Description);
        //}

        //return new CommandResult(true, "Updated packages");
    }
}

namespace Katzi.PackageManager.Commands;

public readonly struct MultiUninstallCommand(string[] packageNames, bool force = false, bool dependencies = false) : ICommand
{
    private readonly string[] _packageNames = packageNames;
    private readonly bool _force = force;
    private readonly bool _dependencies = dependencies;

    public CommandResult Execute(PackageDatabase database)
    {
        bool anyWasNotOk = false;

        foreach (string package in _packageNames)
        {
            UninstallCommand uninstallCommand = new(package, _force, _dependencies);
            CommandResult uninstallResult = uninstallCommand.Execute(database);

            if (!uninstallResult.Ok)
            {
                anyWasNotOk = true;
                Logger.Print(ErrorLevel.Error, uninstallResult.Description);
            }
        }

        return new CommandResult(!anyWasNotOk, anyWasNotOk ? $"Some (or all) packages failed to uninstall" : "All packages uninstalled successfully");
    }
}

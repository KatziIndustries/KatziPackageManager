namespace Katzi.PackageManager.Commands;

public readonly struct MultiInstallCommand(string[] packageNames, bool force = false, bool reinstall = false) : ICommand
{
    private readonly string[] _packageNames = packageNames;
    private readonly bool _force = force;
    private readonly bool _reinstall = reinstall;

    public CommandResult Execute(PackageDatabase database, Action<CommandLog>? log = null)
    {
        bool anyWasNotOk = false;

        foreach (string package in _packageNames)
        {
            InstallCommand installCommand = new(package, _force, _reinstall);
            CommandResult installResult = installCommand.Execute(database, log);

            if (!installResult.Ok)
            {
                anyWasNotOk = true;
                log?.Invoke(new(ErrorLevel.Error, installResult.Description));
            }
        }

        return new CommandResult(!anyWasNotOk, anyWasNotOk ? $"Some (or all) packages failed to install" : "All packages installed successfully");
    }
}

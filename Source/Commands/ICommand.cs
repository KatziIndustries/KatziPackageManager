namespace Katzi.PackageManager.Commands;

public interface ICommand
{
    public CommandResult Execute(PackageDatabase database);
}

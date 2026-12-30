namespace Katzi.PackageManager.Commands;

public struct ErrorCommand(ErrorLevel errorLevel, string errorMessage) : ICommand
{
    public event EventHandler<CommandLog>? Logs;

    public readonly string ErrorMessage = errorMessage;
    public readonly ErrorLevel ErrorLevel = errorLevel;

    public readonly CommandResult Execute(PackageDatabase database) { return new(ErrorLevel != ErrorLevel.Error, ErrorMessage); }
}

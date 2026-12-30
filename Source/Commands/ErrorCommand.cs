namespace Katzi.PackageManager.Commands;

public struct ErrorCommand(ErrorLevel errorLevel, string errorMessage) : ICommand
{
    public readonly string ErrorMessage = errorMessage;
    public readonly ErrorLevel ErrorLevel = errorLevel;

    public readonly CommandResult Execute(PackageDatabase database, Action<CommandLog>? log = null) { return new(ErrorLevel != ErrorLevel.Error, ErrorMessage); }
}

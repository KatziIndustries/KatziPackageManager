namespace Katzi.PackageManager.Commands;

public readonly struct CommandLog(ErrorLevel errorLevel, string message)
{
    public readonly ErrorLevel ErrorLevel = errorLevel;
    public readonly string Message = message;
}

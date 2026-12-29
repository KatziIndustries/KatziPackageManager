using Katzi.PackageManager;

public static class Logger
{
    public static void Log(ErrorLevel errorLevel, string message)
    {
        switch (errorLevel)
        {
            case ErrorLevel.Info:
                Log(message);
                break;

            case ErrorLevel.Warning:
                LogWarn(message);
                break;

            case ErrorLevel.Error:
                LogError(message);
                break;

            case ErrorLevel.Yay:
                LogSuccess(message);
                break;
        }
    }

    public static void Log(string message)
    {
        LogColored(ConsoleColor.White, message);
    }

    public static void LogWarn(string message)
    {
        LogColored(ConsoleColor.Yellow, message);
    }

    public static void LogError(string message)
    {
        LogColored(ConsoleColor.Red, message);
    }

    public static void LogSuccess(string message)
    {
        LogColored(ConsoleColor.Green, message);
    }

    private static void LogColored(ConsoleColor color, string message)
    {
        Console.WriteLine(GetPrefix(color) + message);
    }

    private static string GetPrefix(ConsoleColor color) =>
        color switch
        {
            ConsoleColor.Red => $"\e[0;31m",
            ConsoleColor.Yellow => $"\e[0;33m",
            ConsoleColor.White => $"\e[0;37m",
            ConsoleColor.Green => $"\e[0;32m",
            _ => "\e[0;37m"
        };

}

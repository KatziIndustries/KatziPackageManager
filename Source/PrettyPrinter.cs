namespace Katzi.PackageManager;

internal static class PrettyPrinter
{
    public static void Print(ErrorLevel errorLevel, string message)
    {
        switch (errorLevel)
        {
            case ErrorLevel.Info: Print(ConsoleColor.White, message); break;
            case ErrorLevel.Warning: Print(ConsoleColor.Yellow, message); break;
            case ErrorLevel.Error: Print(ConsoleColor.Red, message); break;
            case ErrorLevel.Yay: Print(ConsoleColor.Green, message); break;
        }
    }

    public static void Write(ErrorLevel errorLevel, string message)
    {
        switch (errorLevel)
        {
            case ErrorLevel.Info: Write(ConsoleColor.White, message); break;
            case ErrorLevel.Warning: Write(ConsoleColor.Yellow, message); break;
            case ErrorLevel.Error: Write(ConsoleColor.Red, message); break;
            case ErrorLevel.Yay: Write(ConsoleColor.Green, message); break;
        }
    }

    private static void Print(ConsoleColor color, string text)
    {
        Console.ForegroundColor = color;

        Console.WriteLine(text);

        Console.ResetColor();
    }

    private static void Write(ConsoleColor color, string text)
    {
        Console.ForegroundColor = color;

        Console.Write(text);

        Console.ResetColor();
    }
}

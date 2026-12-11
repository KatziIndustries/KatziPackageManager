using System.Text;
using Katzi.Package;
using KatziPackageManager.Commands;

public static class Util
{
    public static string ReadStream(Stream stream)
    {
        stream.Position = 0;
        using StreamReader reader = new(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    public static byte[] ReadAllBytes(Stream stream)
    {
        stream.Position = 0;
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return ms.ToArray();
    }

    public static string MetadataToString(Metadata metadata)
    {
        string data =
        $"""
        {metadata.Name} {metadata.Version}: 
         Description: {metadata.Description}
         Type: {metadata.Type}
         Url: {metadata.Url}
        """;

        if (metadata.Dependencies.Length > 0)
        {
            data += "\nDependencies:";
            foreach (string dependency in metadata.Dependencies)
            {
                data += $"\n - {dependency}";
            }
        }
        else data += "\nPackage has no dependencies";

        return data;
    }

    public static void PrintVerify(VerifyCommand verifyCommand)
    {
        if (verifyCommand.MissingRequiredFiles.Length > 0)
        {
            PrettyPrinter.Print(ErrorLevel.Error, "Missing required files:");

            foreach (string missingRequired in verifyCommand.MissingRequiredFiles)
                PrettyPrinter.Print(ErrorLevel.Info, $" - {missingRequired}");
        }
        else PrettyPrinter.Print(ErrorLevel.Yay, "All required files found");

        if (verifyCommand.MissingOptionalFiles.Length > 0)
        {
            PrettyPrinter.Print(ErrorLevel.Warning, "Missing optional files:");

            foreach (string missingRequired in verifyCommand.MissingOptionalFiles)
                PrettyPrinter.Print(ErrorLevel.Info, $" - {missingRequired}");
        }
        else PrettyPrinter.Print(ErrorLevel.Yay, "All optional files found");

        if (verifyCommand.UnknownFiles.Length > 0)
        {
            PrettyPrinter.Print(ErrorLevel.Error, "Unknown files:");

            foreach (string missingRequired in verifyCommand.UnknownFiles)
                PrettyPrinter.Print(ErrorLevel.Info, $" - {missingRequired}");
        }
    }
}

using System.Runtime.InteropServices;
using System.Text;
using Katzi.Package;
using Katzi.PackageManager.Commands;

namespace Katzi.PackageManager;

internal static class Util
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

    public static List<int> ExtractVersion(string versionString)
    {
        List<int> denominators = [];

        StringBuilder sb = new();
        for (int i = 0; i < versionString.Length; i++)
        {
            if (versionString[i] != '.')
                sb.Append(versionString[i]);
            else
            {
                denominators.Add(int.Parse(sb.ToString()));
                sb.Clear();
            }
        }

        denominators.Add(int.Parse(sb.ToString()));
        sb.Clear();

        return denominators;
    }

    public static bool VersionIsGreater(List<int> version1, List<int> version2)
    {
        bool greater = false;

        for (int i = 0; i < version1.Count; i++)
        {
            if (i > version2.Count - 1)
                return true;

            if (version1[i] > version2[i])
            {
                greater = true;
                break;
            }
            else if (version1[i] < version2[i])
            {
                break;
            }
            else if (version1[i] == version2[i])
                continue;
        }

        return greater;
    }

    public static string MetadataToString(Metadata metadata)
    {
        string data =
        $"""
        {metadata.Name} {metadata.Version}: 
         Description: {metadata.Description}
         Type: {metadata.Type}
         Url: {metadata.Url}
         Architecture: {metadata.Architecture}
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
        if (verifyCommand.Report.MissingRequired.Length > 0)
        {
            PrettyPrinter.Print(ErrorLevel.Error, "Missing required files:");

            foreach (string missingRequired in verifyCommand.Report.MissingRequired)
                PrettyPrinter.Print(ErrorLevel.Info, $" - {missingRequired}");
        }
        else PrettyPrinter.Print(ErrorLevel.Yay, "All required files found");

        if (verifyCommand.Report.MissingOptional.Length > 0)
        {
            PrettyPrinter.Print(ErrorLevel.Warning, "Missing optional files:");

            foreach (string missingRequired in verifyCommand.Report.MissingOptional)
                PrettyPrinter.Print(ErrorLevel.Info, $" - {missingRequired}");
        }
        else PrettyPrinter.Print(ErrorLevel.Yay, "All optional files found");

        if (verifyCommand.Report.UnknownFiles.Length > 0)
        {
            PrettyPrinter.Print(ErrorLevel.Error, "Unknown files:");

            foreach (string missingRequired in verifyCommand.Report.UnknownFiles)
                PrettyPrinter.Print(ErrorLevel.Info, $" - {missingRequired}");
        }

        if (verifyCommand.MissingMetadata.Length > 0)
        {
            PrettyPrinter.Print(ErrorLevel.Error, "Missing Metadata:");

            foreach (string missingRequired in verifyCommand.MissingMetadata)
                PrettyPrinter.Print(ErrorLevel.Info, $" - {missingRequired}");
        }

        if (verifyCommand.Report.CriticalErrors.Length > 0)
        {
            PrettyPrinter.Print(ErrorLevel.Error, "Critical errors:");
            foreach (string critical in verifyCommand.Report.CriticalErrors)
                PrettyPrinter.Print(ErrorLevel.Info, $" - {critical}");
        }

        if (verifyCommand.Report.NonCriticalErrors.Length > 0)
        {
            PrettyPrinter.Print(ErrorLevel.Warning, "Non-critical errors:");
            foreach (string critical in verifyCommand.Report.NonCriticalErrors)
                PrettyPrinter.Print(ErrorLevel.Info, $" - {critical}");
        }
    }

    public static string? GetArchitectureString()
    {
        return RuntimeInformation.ProcessArchitecture switch
        {
            Architecture.X64 => "x86_64",
            Architecture.Arm64 => "aarch64",

            _ => null
        };
    }
}

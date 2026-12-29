using Katzi.Package;

namespace Katzi.PackageManager.Commands;

public struct VerifyCommand(string packageDirPath) : ICommand
{
    public readonly string PackageDirPath = packageDirPath;

    public PackageVerificationReport Report;
    public string[] MissingMetadata { get; private set; } = [];

    public CommandResult Execute(PackageDatabase database)
    {
        Report = KatziPackager.Verify(PackageDirPath);
        MissingMetadata = Metadata.GetMissingEntries(File.ReadAllText(Path.Combine(PackageDirPath, "metadata"))).ToArray();

        return new CommandResult(Report.Verified, Report.Verified ? "Package is katzi certified! :3" : "Package is not katzi certified 3:");
    }

    public readonly void Print()
    {
        if (Report.MissingRequired.Length > 0)
        {
            Logger.Print(ErrorLevel.Error, "Missing required files:");

            foreach (string missingRequired in Report.MissingRequired)
                Logger.Print(ErrorLevel.Info, $" - {missingRequired}");
        }
        else Logger.Print(ErrorLevel.Yay, "All required files found");

        if (Report.MissingOptional.Length > 0)
        {
            Logger.Print(ErrorLevel.Warning, "Missing optional files:");

            foreach (string missingRequired in Report.MissingOptional)
                Logger.Print(ErrorLevel.Info, $" - {missingRequired}");
        }
        else Logger.Print(ErrorLevel.Yay, "All optional files found");

        if (Report.UnknownFiles.Length > 0)
        {
            Logger.Print(ErrorLevel.Error, "Unknown files:");

            foreach (string missingRequired in Report.UnknownFiles)
                Logger.Print(ErrorLevel.Info, $" - {missingRequired}");
        }

        if (MissingMetadata.Length > 0)
        {
            Logger.Print(ErrorLevel.Error, "Missing Metadata:");

            foreach (string missingRequired in MissingMetadata)
                Logger.Print(ErrorLevel.Info, $" - {missingRequired}");
        }

        if (Report.CriticalErrors.Length > 0)
        {
            Logger.Print(ErrorLevel.Error, "Critical errors:");
            foreach (string critical in Report.CriticalErrors)
                Logger.Print(ErrorLevel.Info, $" - {critical}");
        }

        if (Report.NonCriticalErrors.Length > 0)
        {
            Logger.Print(ErrorLevel.Warning, "Non-critical errors:");
            foreach (string critical in Report.NonCriticalErrors)
                Logger.Print(ErrorLevel.Info, $" - {critical}");
        }
    }
}

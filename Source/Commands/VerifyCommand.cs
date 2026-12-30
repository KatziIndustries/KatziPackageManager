using Katzi.Package;

namespace Katzi.PackageManager.Commands;

public struct VerifyCommand(string packageDirPath) : ICommand
{
    public readonly string PackageDirPath = packageDirPath;

    public PackageVerificationReport Report;
    public string[] MissingMetadata { get; private set; } = [];

    public CommandResult Execute(PackageDatabase database, Action<CommandLog>? log = null)
    {
        Report = KatziPackager.Verify(PackageDirPath);
        MissingMetadata = Metadata.GetMissingEntries(File.ReadAllText(Path.Combine(PackageDirPath, "metadata"))).ToArray();

        return new CommandResult(Report.Verified, Report.Verified ? "Package is katzi certified! :3" : "Package is not katzi certified 3:");
    }

    public readonly void Print(Action<CommandLog>? log = null)
    {
        if (Report.MissingRequired.Length > 0)
        {
            log?.Invoke(new(ErrorLevel.Error, "Missing required files:"));

            foreach (string missingRequired in Report.MissingRequired)
                log?.Invoke(new(ErrorLevel.Info, $" - {missingRequired}"));
        }
        else log?.Invoke(new(ErrorLevel.Yay, "All required files found"));

        if (Report.MissingOptional.Length > 0)
        {
            log?.Invoke(new(ErrorLevel.Warning, "Missing optional files:"));

            foreach (string missingRequired in Report.MissingOptional)
                log?.Invoke(new(ErrorLevel.Info, $" - {missingRequired}"));
        }
        else log?.Invoke(new(ErrorLevel.Yay, "All optional files found"));

        if (Report.UnknownFiles.Length > 0)
        {
            log?.Invoke(new(ErrorLevel.Error, "Unknown files:"));

            foreach (string missingRequired in Report.UnknownFiles)
                log?.Invoke(new(ErrorLevel.Info, $" - {missingRequired}"));
        }

        if (MissingMetadata.Length > 0)
        {
            log?.Invoke(new(ErrorLevel.Error, "Missing Metadata:"));

            foreach (string missingRequired in MissingMetadata)
                log?.Invoke(new(ErrorLevel.Info, $" - {missingRequired}"));
        }

        if (Report.CriticalErrors.Length > 0)
        {
            log?.Invoke(new(ErrorLevel.Error, "Critical errors:"));
            foreach (string critical in Report.CriticalErrors)
                log?.Invoke(new(ErrorLevel.Info, $" - {critical}"));
        }

        if (Report.NonCriticalErrors.Length > 0)
        {
            log?.Invoke(new(ErrorLevel.Warning, "Non-critical errors:"));
            foreach (string critical in Report.NonCriticalErrors)
                log?.Invoke(new(ErrorLevel.Info, $" - {critical}"));
        }
    }
}

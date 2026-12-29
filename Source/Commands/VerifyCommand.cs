using Katzi.Package;

namespace Katzi.PackageManager.Commands;

public struct VerifyCommand(string packageDirPath) : ICommand
{
    public readonly string PackageDirPath = packageDirPath;

    public PackageVerificationReport Report;
    public string[] MissingMetadata { get; private set; } = [];

    public CommandResult Execute()
    {
        Report = KatziPackager.Verify(PackageDirPath);
        MissingMetadata = Metadata.GetMissingEntries(File.ReadAllText(Path.Combine(PackageDirPath, "metadata"))).ToArray();

        return new CommandResult(Report.Verified, Report.Verified ? "Package is katzi certified! :3" : "Package is not katzi certified 3:");
    }
}

using Katzi.Package;

namespace KatziPackageManager.Commands;

public struct VerifyCommand(string packageDirPath) : ICommand
{
    public readonly string PackageDirPath = packageDirPath;

    public string[] MissingRequiredFiles { get; private set; } = [];
    public string[] MissingOptionalFiles { get; private set; } = [];
    public string[] UnknownFiles { get; private set; } = [];
    public string[] MissingMetadata { get; private set; } = [];

    public CommandResult Execute()
    {
        MissingRequiredFiles = KatziPackager.GetMissingRequiredFiles(PackageDirPath);
        MissingOptionalFiles = KatziPackager.GetMissingOptionalFiles(PackageDirPath);
        UnknownFiles = KatziPackager.GetUnknownFiles(PackageDirPath);
        MissingMetadata = Metadata.GetMissingEntries(File.ReadAllText(Path.Combine(PackageDirPath, "metadata"))).ToArray();

        bool ok = (MissingRequiredFiles.Length == 0) && (UnknownFiles.Length == 0) && (MissingMetadata.Length == 0);

        return new CommandResult(ok, ok ? "Package is katzi certified! :3" : "Package is not katzi certified 3:");
    }
}

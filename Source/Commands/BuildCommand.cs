using Katzi.Package;

namespace Katzi.PackageManager.Commands;

public struct BuildCommand(string packagePath, string? outputDir = null) : ICommand
{
    public string OutputFileLocation { get; private set; } = "";
    public readonly string PackagePath = packagePath;
    public readonly string? PreferredOutputDir = outputDir;

    public VerifyCommand? VerifyCommand { get; private set; }

    public CommandResult Execute(PackageDatabase database, Action<CommandLog>? log = null)
    {
        if (!Directory.Exists(PackagePath))
        {
            return new CommandResult(false, $"Directory at '{PackagePath}' doesn't exist");
        }

        VerifyCommand verify = new(PackagePath);
        CommandResult result = verify.Execute(database, log);

        if (!result.Ok)
        {
            VerifyCommand = verify;
            return result;
        }

        try
        {

            OutputFileLocation = KatziPackager.Create(PackagePath, PreferredOutputDir) ?? "";
        }
        catch (IOException)
        {
            return new CommandResult(false, "A built package with the same name already exists at the output path");
        }

        return new CommandResult(true, "Succesfully built package!");
    }
}

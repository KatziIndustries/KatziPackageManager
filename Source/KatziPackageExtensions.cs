using Katzi.Package;
using Katzi.PackageManager.Commands;

namespace Katzi.PackageManager;

public static class KatziPackageExtensions
{
    public static KatziPackage? FromFile(string file)
    {
        if (File.Exists(file))
        {
            string path = Path.GetFullPath(file);
            return new(new FileStream(path, FileMode.Open), file);
        }
        else
        {
            Logger.Print(ErrorLevel.Error, $"Failed to find file at '{file}'");
            return null;
        }
    }

    public static KatziPackage? FromKur(string packageName, PackageDatabase database)
    {
        QueryCommand versionQuery = new(packageName);
        versionQuery.Execute(database);

        if (versionQuery.PackageNameFull == null)
        {
            Logger.Print(ErrorLevel.Error, $"No '{packageName}' version found for {Util.GetArchitectureString()}");
            return null;
        }

        packageName = versionQuery.PackageNameFull;

        GetCommand getCommand = new(packageName);
        CommandResult getResult = getCommand.Execute(database);

        if (getResult.Ok)
            return new(getCommand.File!, packageName);
        else
        {
            Logger.Print(ErrorLevel.Error, getResult.Description);
            return null;
        }
    }
}

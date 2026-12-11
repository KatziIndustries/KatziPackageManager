using KatziPackageManager.Commands;

internal static class Program
{
    public const string VERSION = "1.0.0";

    public const string DataPath = "/usr/share/kpm";

    public static void Main(string[] args)
    {
        SQLitePCL.Batteries_V2.Init();

        Directory.CreateDirectory(DataPath);
        ICommand command = CliParser.Parse(args);

        CommandResult result = command.Execute();
        ErrorLevel errorLevel = result.Ok ? ErrorLevel.Yay : ErrorLevel.Error;

        switch (command)
        {
            case VerifyCommand verifyCommand:
                Util.PrintVerify(verifyCommand);
                PrettyPrinter.Print(errorLevel, result.Description);
                break;

            case BuildCommand buildCommand:
                if (!result.Ok)
                {
                    PrettyPrinter.Print(ErrorLevel.Error, result.Description);

                    if (buildCommand.VerifyCommand != null)
                        Util.PrintVerify(buildCommand.VerifyCommand!.Value);
                }
                else
                {
                    PrettyPrinter.Print(ErrorLevel.Yay, result.Description);
                    PrettyPrinter.Print(ErrorLevel.Info, $"The package can be found at '{buildCommand.OutputFileLocation}'");
                }
                break;

            case InstallCommand installCommand:
                PrettyPrinter.Print(errorLevel, result.Description);
                break;

            case InfoCommand infoCommand:
                if (result.Description != string.Empty)
                    PrettyPrinter.Print(errorLevel, result.Description);
                break;

            case UploadCommand uploadCommand:
                PrettyPrinter.Print(errorLevel, result.Description);
                break;

            case UninstallCommand uninstallCommand:
                PrettyPrinter.Print(errorLevel, result.Description);
                break;

            case GetCommand getCommand:
                if (getCommand.File != null)
                {
                    string path = Path.Combine(Directory.GetCurrentDirectory(), $"{getCommand.PackageName}.kpg");

                    if (getCommand.OutputDir != null)
                        path = Path.Combine(Path.GetFullPath(getCommand.OutputDir), $"{getCommand.PackageName}.kpg");

                    if (File.Exists(path) || Directory.Exists(path))
                    {
                        PrettyPrinter.Print(ErrorLevel.Error, $"File at '{path} already exists; aborting'");
                        break;
                    }

                    File.WriteAllBytes(path, Util.ReadAllBytes(getCommand.File));
                    PrettyPrinter.Print(ErrorLevel.Yay, $".kpg has been downloaded to {path}");
                }
                else PrettyPrinter.Print(ErrorLevel.Error, "Failed to get package");
                break;

            case QueryCommand queryCommand:
                if (!result.Ok)
                    PrettyPrinter.Print(ErrorLevel.Error, $"Failed to query package metadata: {queryCommand.StatusCode}");
                else if (queryCommand.Metadata != null)
                    PrettyPrinter.Print(ErrorLevel.Info, Util.MetadataToString(queryCommand.Metadata));
                else
                    PrettyPrinter.Print(ErrorLevel.Error, $"Metadata is null somehow");
                break;

            case ListCommand listCommand:
                if (listCommand.Packages.Count > 0)
                {
                    PrettyPrinter.Print(ErrorLevel.Info, listCommand.Local ? "Installed packages:" : "Available packages in the kur:");
                    List<string> packages = PackageDatabase.Packages.Select(s => s.Name).ToList();

                    foreach (string package in listCommand.Packages)
                        PrettyPrinter.Print(ErrorLevel.Info, $" - {package}" + ((packages.Contains(package) && !listCommand.Local) ? " (Installed)" : ""));
                }
                else PrettyPrinter.Print(ErrorLevel.Info, "No packages available" + (listCommand.Local ? " locally" : " in the kur"));
                break;

            case ErrorCommand errorCommand:
                PrettyPrinter.Print(errorCommand.ErrorLevel, errorCommand.ErrorMessage);
                break;
        }

        PackageDatabase.Close();
    }
}

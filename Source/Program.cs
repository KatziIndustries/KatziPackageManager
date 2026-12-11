using KatziPackageManager.Commands;

internal static class Program
{
    public const string VERSION = "1.0.0";

    public static string DataPath => Path.Combine("/usr/share", "kpm");

    public static void Main(string[] args)
    {
        Directory.CreateDirectory(DataPath);

#if STATIC_SQLITE
        SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_internal());
#else
        SQLitePCL.Batteries_V2.Init();
#endif

        ICommand command = CliParser.Parse(args);

        command.Execute();

        switch (command)
        {
            case VerifyCommand verifyCommand:
                verifyCommand.Print();
                break;

            case BuildCommand buildCommand:
                if (!buildCommand.Ok)
                    PrettyPrinter.Print(ErrorLevel.Error, "Failed to build package");
                else
                {
                    PrettyPrinter.Print(ErrorLevel.Yay, "Successfully built package!");
                    PrettyPrinter.Print(ErrorLevel.Info, $"The package can be found at '{buildCommand.OutputFileLocation}'");
                }
                break;

            case InstallCommand installCommand:
                if (!installCommand.Ok)
                    PrettyPrinter.Print(ErrorLevel.Error, "Failed to install package");
                else
                    PrettyPrinter.Print(ErrorLevel.Yay, "Installed package successfully!");
                break;

            case InfoCommand infoCommand:
                if (!infoCommand.Ok)
                    PrettyPrinter.Print(ErrorLevel.Error, $"Couldn't find package '{infoCommand.PackageName}'");
                break;

            case UploadCommand uploadCommand:
                if (!uploadCommand.Ok)
                    PrettyPrinter.Print(ErrorLevel.Error, $"Failed to upload package" + (" " + uploadCommand.Response != null ? " " + $"{(int?)(uploadCommand.Response?.StatusCode)} {uploadCommand.Response?.StatusCode}" : ""));
                else
                    PrettyPrinter.Print(ErrorLevel.Yay, $"Successfully uploaded package!");
                break;

            case UninstallCommand uninstallCommand:
                if (!uninstallCommand.Ok)
                    PrettyPrinter.Print(ErrorLevel.Error, $"Failed to find package '{uninstallCommand.PackageName}'");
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

                    File.WriteAllText(path, Util.ReadStream(getCommand.File));
                    PrettyPrinter.Print(ErrorLevel.Yay, $".kpg has been downloaded to {path}");
                }
                else PrettyPrinter.Print(ErrorLevel.Error, "Failed to get package");
                break;

            case QueryCommand queryCommand:
                if (!queryCommand.Ok)
                    PrettyPrinter.Print(ErrorLevel.Error, $"Failed to query package metadata: {queryCommand.StatusCode}");
                else if (queryCommand.Metadata != null)
                    PrettyPrinter.Print(ErrorLevel.Info, Util.MetadataToString(queryCommand.Metadata));
                else
                    PrettyPrinter.Print(ErrorLevel.Error, $"Metadata is null somehow");
                break;

            case ErrorCommand errorCommand:
                PrettyPrinter.Print(errorCommand.ErrorLevel, errorCommand.ErrorMessage);
                break;
        }

        PackageDatabase.Close();
    }
}

using KatziPackageManager.Commands;

internal static class Program
{
    public static string DataPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "kpm");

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
                    PrettyPrinter.Print(ErrorLevel.Error, $"Failed to upload package" + (" " + uploadCommand.Response != null ? uploadCommand.Response?.StatusCode : ""));
                else
                    PrettyPrinter.Print(ErrorLevel.Yay, $"Successfully uploaded package!");
                break;

            case UninstallCommand uninstallCommand:
                if (!uninstallCommand.Ok)
                    PrettyPrinter.Print(ErrorLevel.Error, $"Failed to find package '{uninstallCommand.PackageName}'");
                break;

            case ErrorCommand errorCommand:
                PrettyPrinter.Print(errorCommand.ErrorLevel, errorCommand.ErrorMessage);
                break;
        }

        PackageDatabase.Close();
    }
}

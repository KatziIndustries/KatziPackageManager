using System.Runtime.InteropServices;

using Katzi.PackageManager.Commands;

namespace Katzi.PackageManager.Cli;

using Katzi.Package;
using SQLitePCL;

internal static class Program
{
    public const string VERSION = "2.0.3";

    public static int Main(string[] args)
    {
        InitSqlite();

        using PackageDatabase database = new("/usr/share/kpm");

        if (Environment.IsPrivilegedProcess && !database.PackageExists("KatziPackageManager"))
        {
            InstallCommand kpmInstall = new("KatziPackageManager", true);
            kpmInstall.Execute(database, log => Logger.Log(log.ErrorLevel, log.Message));
        }

        ICommand command = CliParser.Parse(args);

        CommandResult result = command.Execute(database, log => Logger.Log(log.ErrorLevel, log.Message));
        ErrorLevel errorLevel = result.Ok ? ErrorLevel.Yay : ErrorLevel.Error;

        switch (command)
        {
            case VerifyCommand verifyCommand:
                verifyCommand.Print(log => Logger.Log(log.ErrorLevel, log.Message));
                Logger.Log(errorLevel, result.Description);
                break;

            case BuildCommand buildCommand:
                if (!result.Ok)
                {
                    Logger.Log(ErrorLevel.Error, result.Description);

                    if (buildCommand.VerifyCommand != null)
                        buildCommand.VerifyCommand!.Value.Print(log => Logger.Log(log.ErrorLevel, log.Message));
                }
                else
                {
                    Logger.Log(ErrorLevel.Yay, result.Description);
                    Logger.Log(ErrorLevel.Info, $"The package can be found at '{buildCommand.OutputFileLocation}'");
                }
                break;

            case InfoCommand infoCommand:
                if (result.Description != string.Empty)
                    Logger.Log(ErrorLevel.Info, result.Description);
                break;

            case GetCommand getCommand:
                if (getCommand.File != null)
                {
                    string path = Path.Combine(Directory.GetCurrentDirectory(), $"{getCommand.PackageName}.kpg");

                    if (getCommand.OutputDir != null)
                    {
                        if (Directory.Exists(getCommand.OutputDir))
                            path = Path.Combine(Path.GetFullPath(getCommand.OutputDir), $"{getCommand.PackageName}.kpg");
                        else
                        {
                            path = Path.GetFullPath(getCommand.OutputDir);
                            Console.WriteLine(path);
                        }
                    }

                    if (File.Exists(path) || Directory.Exists(path))
                    {
                        Logger.Log(ErrorLevel.Error, $"File at '{path} already exists; aborting'");
                        break;
                    }

                    File.WriteAllBytes(path, Util.ReadAllBytes(getCommand.File));
                    Logger.Log(ErrorLevel.Yay, $".kpg has been downloaded to {path}");
                }
                else Logger.Log(ErrorLevel.Error, "Failed to get package");
                break;

            case QueryCommand queryCommand:
                if (!result.Ok)
                    Logger.Log(errorLevel, result.Description);
                else if (queryCommand.PackageNameFull != null)
                    Logger.Log(ErrorLevel.Info, queryCommand.PackageNameFull);
                else
                    Logger.Log(ErrorLevel.Error, $"Stuff is null somehow");
                break;

            case ListCommand listCommand:
                if (listCommand.Packages.Count > 0)
                {
                    Logger.Log(ErrorLevel.Info, !listCommand.Kur ? "Installed packages:" : "Available packages in the kur:");
                    List<string> packages = [];
                    {
                        ListCommand installedPackagesListCommand = new();
                        installedPackagesListCommand.Execute(database);
                        packages = installedPackagesListCommand.Packages;
                    }

                    foreach (string package in listCommand.Packages)
                        Logger.Log(ErrorLevel.Info, $" - {package}" + ((packages.Contains(package) && listCommand.Kur) ? " (Installed)" : ""));
                }
                else Logger.Log(ErrorLevel.Info, "No packages available" + (!listCommand.Kur ? " locally" : " in the kur"));
                break;

            case ErrorCommand errorCommand:
                Logger.Log(errorCommand.ErrorLevel, errorCommand.ErrorMessage);
                break;

            default:
                Logger.Log(errorLevel, result.Description);
                break;
        }

        return result.Ok ? 0 : 1;
    }

    private static void InitSqlite()
    {
        NativeLibrary.SetDllImportResolver(
            typeof(SQLite3Provider_sqlite3).Assembly,
            (name, assembly, searchPath) =>
            {
                if (name != "sqlite3") return IntPtr.Zero;

                foreach (var candidate in new[] { "libsqlite3.so.0", "libsqlite3.so", "sqlite3" })
                {
                    if (NativeLibrary.TryLoad(candidate, assembly, searchPath, out var handle))
                        return handle;
                }
                return IntPtr.Zero;
            });

        raw.SetProvider(new SQLite3Provider_sqlite3());
    }
}

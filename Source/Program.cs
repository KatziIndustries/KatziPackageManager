using System.Reflection;
using System.Runtime.InteropServices;
using Katzi.Package;
using KatziPackageManager.Commands;
using SQLitePCL;

internal static class Program
{
    public const string VERSION = "1.2.2";

    public const string DataPath = "/usr/share/kpm";

    public static int Main(string[] args)
    {
        InitSqlite();

        if (Environment.IsPrivilegedProcess)
        {
            PackageDatabase.TryInitDatabase();
        }

        //PackageDatabase.AddOrUpdatePackage(new()
        //{
        //    Dependencies = [],
        //    Description = "KKatzi",
        //    Files = ["/usr/bin/miau"],
        //    Name = "KatziPackage",
        //    Type = (long)PackageType.Application,
        //    Url = "httdawijkdjklaw",
        //    Version = "0.0.1",
        //});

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

            case InfoCommand infoCommand:
                if (result.Description != string.Empty)
                    PrettyPrinter.Print(ErrorLevel.Info, result.Description);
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
                    PrettyPrinter.Print(errorLevel, result.Description);
                else if (queryCommand.PackageNameFull != null)
                    PrettyPrinter.Print(ErrorLevel.Info, queryCommand.PackageNameFull);
                else
                    PrettyPrinter.Print(ErrorLevel.Error, $"Stuff is null somehow");
                break;

            case ListCommand listCommand:
                if (listCommand.Packages.Count > 0)
                {
                    PrettyPrinter.Print(ErrorLevel.Info, !listCommand.Kur ? "Installed packages:" : "Available packages in the kur:");
                    List<string> packages = PackageDatabase.Packages.Select(s => s.Name).ToList();

                    foreach (string package in listCommand.Packages)
                        PrettyPrinter.Print(ErrorLevel.Info, $" - {package}" + ((packages.Contains(package) && listCommand.Kur) ? " (Installed)" : ""));
                }
                else PrettyPrinter.Print(ErrorLevel.Info, "No packages available" + (!listCommand.Kur ? " locally" : " in the kur"));
                break;

            case ErrorCommand errorCommand:
                PrettyPrinter.Print(errorCommand.ErrorLevel, errorCommand.ErrorMessage);
                break;

            default:
                PrettyPrinter.Print(errorLevel, result.Description);
                break;
        }

        PackageDatabase.Close();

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

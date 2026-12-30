using System.Reflection;
using Katzi.PackageManager.Commands;

namespace Katzi.PackageManager.Cli;

public static class CliParser
{
    private const string UsageText =
    """
    KatziPackageManager - The Katzi Package Manager :P

    Usage:
        kpm <command> [arguments] [options]

    The "kur" is the remote package repository.

    build <directory> [-o <output dir>]
        Build a .kpg from a directory.
        Output defaults to the current directory.

    verify <directory>
        Check whether a directory can be built as a .kpg.

    upload <package path>
        Upload a .kpg file to the kur.

    install <package name | path to .kpg>... [options]
        Install packages from the kur (by name) or from local .kpg files.
        Arguments ending in .kpg are treated as file paths.

        Options:
            -r, --reinstall         Reinstall the package if its already installed.
            -f, --force             Overwrite all already existing files that are in the way.

    uninstall <package name>... [options]
        Remove an installed package.

        Options:
            -d, --dependencies      Also remove all dependencies recursively (by force if --force is set).
            -f, --force             Remove the package even if another package depends on it.
    update
        Updates installed packages if there are updates available.

    info <package name> [-k, --kur]
        Show details of a locally installed (or in the kur when -k is set) package.

    get <package name> [-o <output dir>]
        Download a .kpg from the kur without installing it.
        Output defaults to the current directory.

    list [-k, --kur]
        List installed packages.
        With -k, list packages in the kur instead.

    General options:
        -h, --help       Show this help
        -v, --version    Show version

    Examples:
        kpm build ./MyPackage -o ./out
        kpm install MyPackage
        kpm install ./out/MyPackage.kpg
        kpm katzi
    """;

    public static ICommand Parse(string[] args)
    {
        if (args.Length == 0)
            return new ErrorCommand(ErrorLevel.Info, UsageText);

        string[] argsWithoutFlags = args.Where(s => !s.StartsWith("-") && !s.StartsWith("--")).ToArray();

        switch (args[0])
        {
            case "-h" or "--help":
                return new ErrorCommand(ErrorLevel.Info, UsageText);

            case "-v" or "--version":
                return new ErrorCommand(ErrorLevel.Info, $"KatziPackageManager {Program.VERSION}");

            case "verify":
                if (argsWithoutFlags.Length > 1)
                    return new VerifyCommand(Path.GetFullPath(argsWithoutFlags[1]));
                else
                    return new ErrorCommand(ErrorLevel.Error, "No directory specified");

            case "build":
                if (argsWithoutFlags.Length > 1)
                {
                    string? outputDir = GetPositionalParameterString(["-o"], args);
                    return new BuildCommand(Path.GetFullPath(argsWithoutFlags[1]), outputDir == null ? null : Path.GetFullPath(outputDir));
                }
                else
                    return new ErrorCommand(ErrorLevel.Error, "No directory specified");

            case "install":
                if (argsWithoutFlags.Length > 1)
                {
                    if (argsWithoutFlags.Length == 2)
                        return new InstallCommand(argsWithoutFlags[1], GetPositionalParameter(["-f", "--force"], args), GetPositionalParameter(["-r", "--reinstall"], args));
                    else
                        return new MultiInstallCommand(argsWithoutFlags[1..argsWithoutFlags.Length], GetPositionalParameter(["-f", "--force"], args), GetPositionalParameter(["-r", "--reinstall"], args));
                }
                else
                    return new ErrorCommand(ErrorLevel.Error, "No package specified");

            case "info":
                if (argsWithoutFlags.Length > 1)
                    return new InfoCommand(argsWithoutFlags[1], GetPositionalParameter(["-k", "--kur"], args));
                else
                    return new ErrorCommand(ErrorLevel.Error, "No package specified");

            case "upload":
                if (argsWithoutFlags.Length > 1)
                    return new UploadCommand(Path.GetFullPath(argsWithoutFlags[1]));
                else
                    return new ErrorCommand(ErrorLevel.Error, "No package specified");

            case "list":
                return new ListCommand(GetPositionalParameter(["-k", "--kur"], args));

            case "uninstall":
                if (argsWithoutFlags.Length > 1)
                {
                    if (argsWithoutFlags.Length == 2)
                        return new UninstallCommand(argsWithoutFlags[1], GetPositionalParameter(["-f", "--force"], args), GetPositionalParameter(["-d", "--dependencies"], args));
                    else
                        return new MultiUninstallCommand(argsWithoutFlags[1..argsWithoutFlags.Length], GetPositionalParameter(["-f", "--force"], args), GetPositionalParameter(["-d", "--dependencies"], args));
                }
                else
                    return new ErrorCommand(ErrorLevel.Error, "No package specified");

            case "get":
                if (argsWithoutFlags.Length > 1)
                    return new GetCommand(argsWithoutFlags[1], GetPositionalParameterString(["-o"], args));
                else
                    return new ErrorCommand(ErrorLevel.Error, "No package specified");

            case "update":
                return new UpdateCommand();

            case "katzi":
                return new ErrorCommand(ErrorLevel.Info, StreamUtils.ReadString(Assembly.GetAssembly(typeof(PackageDatabase))!.GetManifestResourceStream("KatziPackageManager.KatziAscii.txt")!));

            default:
                return new ErrorCommand(ErrorLevel.Error, $"Unknown command '{args[0]}'");
        }
    }

    private static bool GetPositionalParameter(string[] parameters, string[] args)
    {
        int index = -1;

        foreach (string parameter in parameters)
        {
            index = args.IndexOf(parameter);

            if (index != -1)
                break;
        }

        return index != -1;
    }

    private static string? GetPositionalParameterString(string[] parameters, string[] args)
    {
        int index = -1;

        foreach (string parameter in parameters)
        {
            index = args.IndexOf(parameter);

            if (index != -1)
                break;
        }

        if (index == -1)
            return null;

        if (index == args.Length - 1)
            return null;

        return args[index + 1];
    }
}

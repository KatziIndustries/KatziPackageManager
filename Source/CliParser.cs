using KatziPackageManager.Commands;

public static class CliParser
{
    private const string UsageText =
    """
    KatziPackageManager - The Katzi Package Manager :P
    
    Usage:
        kpm <command> [arguments] [options]
    
    The "kur" is the remote package repository.
    
    Package authoring:
        build <directory> [-o <output dir>]
            Build a .kpg from a directory.
            Output defaults to the current directory.
    
        verify <directory>
            Check whether a directory can be built as a .kpg.
    
        upload <package path>
            Upload a .kpg file to the kur.
    
    Local packages:
        install <package name | path to .kpg>
            Install a package from the kur (by name) or from a local file.
            Arguments ending in .kpg are treated as file paths.
    
        uninstall <package name>
            Remove an installed package.
    
        info <package name>
            Show details of a locally installed package.
    
    Kur (remote):
        query <package name>
            Show details of a package in the kur.
    
        get <package name> [-o <output dir>]
            Download a .kpg from the kur without installing it.
            Output defaults to the current directory.
    
        list [-i, --installed]
            List packages in the kur.
            With -i, list locally installed packages instead.
    
    General options:
        -h, --help       Show this help
        -v, --version    Show version
    
    Examples:
        kpm build ./MyPackage -o ./out
        kpm install MyPackage
        kpm install ./out/MyPackage.kpg
    """;

    public static ICommand Parse(string[] args)
    {
        if (args.Length == 0)
            return new ErrorCommand(ErrorLevel.Info, UsageText);

        switch (args[0])
        {
            case "-h" or "--help":
                return new ErrorCommand(ErrorLevel.Info, UsageText);

            case "-v" or "--version":
                return new ErrorCommand(ErrorLevel.Info, $"KatziPackageManager {Program.VERSION}");

            case "verify":
                if (args.Length > 1)
                    return new VerifyCommand(Path.GetFullPath(args[1]));
                else
                    return new ErrorCommand(ErrorLevel.Error, "No directory specified");

            case "build":
                if (args.Length > 1)
                {
                    string? outputDir = GetPositionalParameter("-o", args);
                    return new BuildCommand(Path.GetFullPath(args[1]), outputDir == null ? null : Path.GetFullPath(outputDir));
                }
                else
                    return new ErrorCommand(ErrorLevel.Error, "No directory specified");

            case "install":
                if (args.Length > 1)
                    return new InstallCommand(args[1]);
                else
                    return new ErrorCommand(ErrorLevel.Error, "No package specified");

            case "info":
                if (args.Length > 1)
                    return new InfoCommand(args[1]);
                else
                    return new ErrorCommand(ErrorLevel.Error, "No package specified");

            case "upload":
                if (args.Length > 1)
                    return new UploadCommand(Path.GetFullPath(args[1]));
                else
                    return new ErrorCommand(ErrorLevel.Error, "No package specified");

            case "list":
                return new ListCommand(args.Contains("--installed") || args.Contains("-i"));

            case "uninstall":
                if (args.Length > 1)
                    return new UninstallCommand(args[1]);
                else
                    return new ErrorCommand(ErrorLevel.Error, "No package specified");

            case "get":
                if (args.Length > 1)
                    return new GetCommand(args[1], GetPositionalParameter("-o", args));
                else
                    return new ErrorCommand(ErrorLevel.Error, "No package specified");

            case "query":
                if (args.Length > 1)
                    return new QueryCommand(args[1]);
                else
                    return new ErrorCommand(ErrorLevel.Error, "No package specified");

            default:
                return new ErrorCommand(ErrorLevel.Error, $"Unknown command '{args[0]}'");
        }
    }

    private static string? GetPositionalParameter(string parameter, string[] args)
    {
        int index = args.IndexOf(parameter);

        if (index == -1)
            return null;

        if (index == args.Length - 1)
            return null;

        return args[index + 1];
    }
}

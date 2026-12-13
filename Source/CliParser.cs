using System.Reflection;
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
        install <package name | path to .kpg>... [options]
            Install packages from the kur (by name) or from local .kpg files.
            Arguments ending in .kpg are treated as file paths.
        
            Options:
                -r, --reinstall         Reinstall the package if its already installed.
                -f, --force             Overwrite all already existing files that are in the way
                
        
        uninstall <package name> [-f, --force]
            Remove an installed package.
            When --force is set, the package gets removed even if another package depends on it.
        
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
        kpm katzi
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
                    string? outputDir = GetPositionalParameterString(["-o"], args);
                    return new BuildCommand(Path.GetFullPath(args[1]), outputDir == null ? null : Path.GetFullPath(outputDir));
                }
                else
                    return new ErrorCommand(ErrorLevel.Error, "No directory specified");

            case "install":
                if (args.Length > 1)
                    return new InstallCommand(args[1], GetPositionalParameter(["-f", "--force"], args), GetPositionalParameter(["-r", "--reinstall"], args));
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
                    return new UninstallCommand(args[1], GetPositionalParameter(["-f", "--force"], args));
                else
                    return new ErrorCommand(ErrorLevel.Error, "No package specified");

            case "get":
                if (args.Length > 1)
                    return new GetCommand(args[1], GetPositionalParameterString(["-o"], args));
                else
                    return new ErrorCommand(ErrorLevel.Error, "No package specified");

            case "query":
                if (args.Length > 1)
                    return new QueryCommand(args[1]);
                else
                    return new ErrorCommand(ErrorLevel.Error, "No package specified");

            case "katzi":
                return new ErrorCommand(ErrorLevel.Info, StreamUtils.ReadString(Assembly.GetExecutingAssembly().GetManifestResourceStream("KatziPackageManager.KatziAscii.txt")!));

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

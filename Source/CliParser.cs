using KatziPackageManager.Commands;

public static class CliParser
{
    private const string UsageText =
    """
    KatziPackageManager
    Usage:
        build (directory) [-o (output dir)]: 
            builds a .kpg from the specified directory
            
        verify (directory): 
            verifies if a directory could be built as a .kpg
            
        install (package path/package name in kur): 
            installs a .kpg from the kur or from a file on the system
            
        uninstall (package name): 
            uninstalls a package
            
        info (package name): 
            gets the information of a locally installed package
            
        query (package name): 
            queries the package information of a package in the kur
            
        upload (package path): 
            uploads a .kpg to the kur

        list [--installed/-i]:
            lists all packages in kur/locally installed

        get (package name) [-o (output dir)]:
            downloads the .kpg corresponding to the package name
    """;

    public static ICommand Parse(string[] args)
    {
        if (args.Length == 0)
            return new ErrorCommand(ErrorLevel.Info, UsageText);

        switch (args[0])
        {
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

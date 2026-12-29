using System.Diagnostics;
using Katzi.Package;

namespace Katzi.PackageManager.Commands;

public struct InstallCommand(string packageName, bool force = false, bool reinstall = false, string prefix = "") : ICommand
{
    public string PackageName { get; private set; } = packageName;
    private bool _force = force;
    private readonly bool _reinstall = reinstall;
    private readonly string _prefix = prefix;

    public CommandResult Execute(PackageDatabase database)
    {
        if (!Environment.IsPrivilegedProcess)
        {
            return new CommandResult(false, "Installing a package requires root privileges");
        }

        if (_reinstall && database.GetPackage(PackageName) != null)
        {
            UninstallCommand uninstallCommand = new(PackageName, true, false, _prefix);
            CommandResult uninstallResult = uninstallCommand.Execute(database);

            if (!uninstallResult.Ok)
            {
                return new CommandResult(false, uninstallResult.Description);
            }
        }
        else
        {
            Package? existingPackage = database.GetPackage(PackageName);
            if (existingPackage != null)
            {
                return new CommandResult(true, $"Package '{PackageName}' has already been installed");
            }
        }

        KatziPackage? katziPackage = null;

        bool installFromKur = false;

        if (PackageName.EndsWith(".kpg"))
        {
            if (File.Exists(PackageName))
            {
                string path = Path.GetFullPath(PackageName);
                katziPackage = new(path);
            }
            else
            {
                return new CommandResult(false, $"Failed to find file at '{PackageName}'");
            }
        }
        else
        {
            installFromKur = true;

            QueryCommand versionQuery = new(PackageName);
            versionQuery.Execute(database);

            if (versionQuery.PackageNameFull == null)
                return new CommandResult(false, $"No package version found for {Util.GetArchitectureString}");

            PackageName = versionQuery.PackageNameFull;

            GetCommand getCommand = new(PackageName);
            CommandResult getResult = getCommand.Execute(database);

            if (getResult.Ok)
                katziPackage = new(getCommand.File!, PackageName);
            else
                return getResult;
        }


        if (katziPackage == null)
        {
            return new CommandResult(false, $"Failed to find package '{PackageName}'");
        }

        Logger.Print(ErrorLevel.Info, _prefix + $"Installing '{katziPackage.Metadata.Name} {katziPackage.Metadata.Version}'" +
            (installFromKur ? " from kur" : " from local file"));

        if (katziPackage.Metadata.Dependencies.Length > 0)
        {
            bool anyDependencyNeededInstall = false;

            Logger.Print(ErrorLevel.Info, _prefix + $"Resolving dependencies for '{katziPackage.Metadata.Name}':");
            foreach (string dependency in katziPackage.Metadata.Dependencies)
            {
                if (database.GetPackage(dependency) != null)
                    continue;

                anyDependencyNeededInstall = true;

                InstallCommand installCommand = new(dependency, _force, false, _prefix + "  | ");
                CommandResult installResult = installCommand.Execute(database);

                if (!installResult.Ok)
                {
                    Logger.Print(ErrorLevel.Error, _prefix + installResult.Description);
                    Fail(katziPackage, null, database);
                    return installResult;
                }
            }

            if (!anyDependencyNeededInstall)
                Logger.Print(ErrorLevel.Yay, _prefix + "  | All dependencies have already been installed");
        }

        DirectoryInfo files = katziPackage.Files;
        List<FileInfo> fileInfos = GetAllFileInfos(files);
        List<string> filePaths = [];

        foreach (var fileInfo in fileInfos)
            filePaths.Add(GetResultingFilePath(fileInfo));

        if (!_force)
        {
            List<string>? wouldOverwrite = WouldOverwrite(fileInfos);
            if (wouldOverwrite != null)
            {
                string description = _prefix + $"Installing '{PackageName}' would overwrite the following files (use --force to skip user verification):";

                foreach (string filePath in wouldOverwrite)
                {
                    description += $"\n{_prefix} - {filePath}";
                }

                Logger.Print(ErrorLevel.Error, description);

                Logger.Write(ErrorLevel.Info, _prefix + "Overwrite anyway? [y/N]: ");
                string? response = Console.ReadLine();

                if (response == null || response == string.Empty || response.ToLower() != "y")
                {
                    Fail(katziPackage, null, database);
                    return new CommandResult(false, $"Couldn't install '{PackageName}', failed to copy files");
                }

                _force = true;
            }
        }

        Package package = new()
        {
            Name = katziPackage.Metadata.Name,
            Description = katziPackage.Metadata.Description,
            Type = (long)katziPackage.Metadata.Type,
            Url = katziPackage.Metadata.Url,
            Version = katziPackage.Metadata.Version,
            Dependencies = katziPackage.Metadata.Dependencies,
            Files = [.. filePaths]
        };

        Logger.Print(ErrorLevel.Info, _prefix + "Adding package to database");
        long packageId = database.AddOrUpdatePackage(package);
        if (packageId == -1)
        {
            Fail(katziPackage, package, database);
            return new CommandResult(false, _prefix + $"Failed to install package: failed to add package to database");
        }

        if (katziPackage.PreInstallScript != null)
        {
            Logger.Print(ErrorLevel.Info, _prefix + "Running pre-install script");
            int exitCode = RunScript(katziPackage.PreInstallScript);

            if (exitCode != 0)
            {
                Fail(katziPackage, package, database);
                return new CommandResult(false, "Failed to run pre-install script");
            }
        }

        Logger.Print(ErrorLevel.Info, _prefix + "Copying files: ");
        foreach (var info in fileInfos)
        {
            string resultingFilePath = GetResultingFilePath(info);

            bool overwrite = File.Exists(resultingFilePath) && _force;

            Logger.Print(overwrite ? ErrorLevel.Warning : ErrorLevel.Info,
                                _prefix + $"  - Copying '{info.FullName}' to '{resultingFilePath}'" + (overwrite ? " (Overwrite)" : ""));

            DirectoryInfo? parent = Directory.GetParent(resultingFilePath);

            if (parent != null)
                Directory.CreateDirectory(parent.FullName);

            try
            {
                File.Copy(info.FullName, resultingFilePath, _force);
            }
            catch (Exception ex)
            {
                Fail(katziPackage, package, database);
                return new CommandResult(false, $"Failed to copy file to destination: {ex.Message}");
            }
        }

        if (katziPackage.PostInstallScript != null)
        {
            Logger.Print(ErrorLevel.Info, _prefix + "Running post-install script");
            int exitCode = RunScript(katziPackage.PostInstallScript);

            if (exitCode != 0)
            {
                Fail(katziPackage, package, database);
                return new CommandResult(false, "Failed to run post-install script");
            }
        }

        katziPackage.Dispose();

        return new CommandResult(true, "Package installed successfully!");
    }

    private readonly int RunScript(string script)
    {
        ProcessStartInfo startInfo = new()
        {
            FileName = Environment.GetEnvironmentVariable("SHELL") ?? "/bin/sh",
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        Process process = Process.Start(startInfo) ?? throw new Exception("Failed to start shell process for running script");
        string prefix = _prefix;

        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data != null)
                Logger.Print(ErrorLevel.Info, prefix + $"  | {e.Data}");
        };

        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data != null)
                Logger.Print(ErrorLevel.Info, prefix + $"  | {e.Data}");
        };

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        using (StreamWriter streamWriter = process.StandardInput)
        {
            streamWriter.Write(script);
        }

        process.WaitForExit();

        return process.ExitCode;
    }

    private void Fail(KatziPackage katzipackage, Package? package, PackageDatabase database)
    {
        Logger.Print(ErrorLevel.Info, _prefix + "Cleaning up...");

        katzipackage.Dispose();

        if (package != null)
        {
            UninstallCommand uninstallCommand = new(package.Name);
            uninstallCommand.Execute(database);
        }
    }

    private List<FileInfo> GetAllFileInfos(DirectoryInfo directoryInfo)
    {
        List<FileInfo> fileInfos = [];
        fileInfos.AddRange([.. directoryInfo.EnumerateFiles()]);

        var directories = directoryInfo.EnumerateDirectories();
        foreach (var directory in directories)
        {
            fileInfos.AddRange(GetAllFileInfos(directory));
        }

        return fileInfos;
    }

    private string GetResultingFilePath(FileInfo info)
    {
        return info.FullName[(info.FullName.IndexOf("files") + "files".Length)..info.FullName.Length];
    }

    private List<string>? WouldOverwrite(List<FileInfo> fileInfos)
    {
        bool wouldOverwrite = false;

        List<string> overridenFiles = [];

        foreach (var info in fileInfos)
        {
            string resultingFilePath = GetResultingFilePath(info);
            bool isOverwrite = File.Exists(resultingFilePath);

            if (isOverwrite)
            {
                wouldOverwrite = true;
                overridenFiles.Add(resultingFilePath);
            }
        }

        if (wouldOverwrite)
            return overridenFiles;

        return null;
    }
}

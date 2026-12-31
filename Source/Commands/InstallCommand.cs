using System.Diagnostics;
using Katzi.Package;

namespace Katzi.PackageManager.Commands;

public struct InstallCommand(string packageName, bool force = false, bool reinstall = false, string prefix = "") : ICommand
{
    public string PackageName { get; private set; } = packageName;
    private readonly bool _force = (packageName == "KatziPackageManager") || force;
    private readonly bool _reinstall = reinstall;
    private readonly string _prefix = prefix;

    public CommandResult Execute(PackageDatabase database, Action<CommandLog>? log = null)
    {
        if (!Environment.IsPrivilegedProcess)
            return new CommandResult(false, "Installing a package requires root privileges");

        if (database.PackageExists(PackageName))
        {
            if (_reinstall)
            {
                UninstallCommand uninstallCommand = new(PackageName, true, false, _prefix);
                CommandResult uninstallResult = uninstallCommand.Execute(database, log);

                if (!uninstallResult.Ok)
                    return new CommandResult(false, uninstallResult.Description);
            }
            else
            {
                return new CommandResult(true, $"Package '{PackageName}' has already been installed");
            }
        }

        bool installFromKur = !PackageName.EndsWith(".kpg");

        using KatziPackage? katziPackage = installFromKur ? KatziPackageExtensions.FromKur(PackageName, database)
                                                          : KatziPackageExtensions.FromFile(PackageName);

        if (katziPackage == null)
            return new CommandResult(false, "");

        log?.Invoke(new(ErrorLevel.Info, _prefix + $"Installing '{katziPackage.Metadata.Name} {katziPackage.Metadata.Version}'" +
            (installFromKur ? " from kur" : " from local file")));

        if (katziPackage.Metadata.Dependencies.Length > 0)
        {
            bool anyDependencyNeededInstall = false;

            log?.Invoke(new(ErrorLevel.Info, _prefix + $"Resolving dependencies for '{katziPackage.Metadata.Name}':"));
            foreach (string dependency in katziPackage.Metadata.Dependencies)
            {
                if (database.GetPackage(dependency) != null)
                    continue;

                anyDependencyNeededInstall = true;

                InstallCommand installCommand = new(dependency, _force, false, _prefix + "  | ");
                CommandResult installResult = installCommand.Execute(database, log);

                if (!installResult.Ok)
                {
                    log?.Invoke(new(ErrorLevel.Error, _prefix + installResult.Description));
                    Fail(katziPackage, null, database, log);
                    return installResult;
                }
            }

            if (!anyDependencyNeededInstall)
                log?.Invoke(new(ErrorLevel.Yay, _prefix + "  | All dependencies have already been installed"));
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
                string description = _prefix + $"Installing '{PackageName}' would overwrite the following files (use --force force overwrite):";

                foreach (string filePath in wouldOverwrite)
                {
                    description += $"\n{_prefix} - {filePath}";
                }

                log?.Invoke(new(ErrorLevel.Error, description));

                Fail(katziPackage, null, database, log);
                return new CommandResult(false, $"Couldn't install '{PackageName}', failed to copy files");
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

        log?.Invoke(new(ErrorLevel.Info, _prefix + "Adding package to database"));
        long packageId = database.AddOrUpdatePackage(package);
        if (packageId == -1)
        {
            Fail(katziPackage, package, database, log);
            return new CommandResult(false, _prefix + $"Failed to install package: failed to add package to database");
        }

        if (katziPackage.PreInstallScript != null)
        {
            log?.Invoke(new(ErrorLevel.Info, _prefix + "Running pre-install script"));
            int exitCode = RunScript(katziPackage.PreInstallScript, log);

            if (exitCode != 0)
            {
                Fail(katziPackage, package, database, log);
                return new CommandResult(false, "Failed to run pre-install script");
            }
        }

        log?.Invoke(new(ErrorLevel.Info, _prefix + "Copying files: "));
        foreach (var info in fileInfos)
        {
            string resultingFilePath = GetResultingFilePath(info);

            bool overwrite = File.Exists(resultingFilePath) && _force;

            log?.Invoke(new(overwrite ? ErrorLevel.Warning : ErrorLevel.Info,
                                _prefix + $"  - Copying '{info.FullName}' to '{resultingFilePath}'" + (overwrite ? " (Overwrite)" : "")));

            DirectoryInfo? parent = Directory.GetParent(resultingFilePath);

            if (parent != null)
                Directory.CreateDirectory(parent.FullName);

            try
            {
                File.Copy(info.FullName, resultingFilePath, _force);
            }
            catch (Exception ex)
            {
                Fail(katziPackage, package, database, log);
                return new CommandResult(false, $"Failed to copy file to destination: {ex.Message}");
            }
        }

        if (katziPackage.PostInstallScript != null)
        {
            log?.Invoke(new(ErrorLevel.Info, _prefix + "Running post-install script"));
            int exitCode = RunScript(katziPackage.PostInstallScript, log);

            if (exitCode != 0)
            {
                Fail(katziPackage, package, database, log, true);
                return new CommandResult(false, "Failed to run post-install script");
            }
        }

        return new CommandResult(true, "Package installed successfully!");
    }

    private readonly int RunScript(string script, Action<CommandLog>? log)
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
                log?.Invoke(new(ErrorLevel.Info, prefix + $"  | {e.Data}"));
        };

        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data != null)
                log?.Invoke(new(ErrorLevel.Info, prefix + $"  | {e.Data}"));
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

    private void Fail(KatziPackage katzipackage, Package? package, PackageDatabase database, Action<CommandLog>? log, bool uninstall = false)
    {
        katzipackage.Dispose();

        if (package != null && uninstall)
        {
            log?.Invoke(new(ErrorLevel.Info, _prefix + "Cleaning up already installed files..."));


            UninstallCommand uninstallCommand = new(package.Name);
            uninstallCommand.Execute(database, log);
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

using System.Diagnostics;
using Katzi.Package;

namespace KatziPackageManager.Commands;

public readonly struct InstallCommand(string packageName, bool force = false, bool reinstall = false, string prefix = "") : ICommand
{
    private readonly string _packageName = packageName;
    private readonly bool _force = force;
    private readonly bool _reinstall = reinstall;
    private readonly string _prefix = prefix;

    public CommandResult Execute()
    {
        if (!Environment.IsPrivilegedProcess)
        {
            return new CommandResult(false, "Installing a package requires root privileges");
        }


        if (_reinstall && PackageDatabase.GetPackage(_packageName) != null)
        {
            UninstallCommand uninstallCommand = new(_packageName, true, _prefix);
            CommandResult uninstallResult = uninstallCommand.Execute();

            if (!uninstallResult.Ok)
            {
                return new CommandResult(false, uninstallResult.Description);
            }
            else
            {
                PrettyPrinter.Print(ErrorLevel.Info, uninstallResult.Description);
            }
        }
        else
        {
            Package? existingPackage = PackageDatabase.GetPackage(_packageName); if (existingPackage != null)
            {
                return new CommandResult(true, $"Package '{_packageName}' has already been installed");
            }
        }

        KatziPackage? katziPackage = null;

        bool installFromKur = false;

        if (_packageName.EndsWith(".kpg") && File.Exists(_packageName))
        {
            string path = Path.GetFullPath(_packageName);
            katziPackage = new(path);
        }
        else if (!_packageName.EndsWith(".kpg"))
        {
            installFromKur = true;

            PrettyPrinter.Print(ErrorLevel.Info, _prefix + $"Downloading '{_packageName}.kpg'");

            GetCommand getCommand = new(_packageName);
            CommandResult getResult = getCommand.Execute();

            if (getResult.Ok)
                katziPackage = new(getCommand.File!, _packageName);
        }


        if (katziPackage == null)
        {
            return new CommandResult(false, $"Failed to find package '{_packageName}'");
        }

        PrettyPrinter.Print(ErrorLevel.Info, _prefix + $"Installing '{katziPackage.Metadata.Name} {katziPackage.Metadata.Version}'" +
            (installFromKur ? " from kur" : " from local file"));

        if (katziPackage.Metadata.Dependencies.Length > 0)
        {
            PrettyPrinter.Print(ErrorLevel.Info, _prefix + $"Resolving dependencies for '{katziPackage.Metadata.Name}':");
            foreach (string dependency in katziPackage.Metadata.Dependencies)
            {
                InstallCommand installCommand = new(dependency, _force, false, _prefix + "  | ");
                CommandResult installResult = installCommand.Execute();

                if (!installResult.Ok)
                {
                    PrettyPrinter.Print(ErrorLevel.Error, _prefix + installResult.Description);
                    Fail(katziPackage, null);
                    return installResult;
                }
                else
                {
                    PrettyPrinter.Print(ErrorLevel.Yay, _prefix + "  | " + installResult.Description);
                }
            }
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
                string description = _prefix + $"Installing '{_packageName}' would overwrite the following files (use --force to install anyway):";

                foreach (string filePath in wouldOverwrite)
                {
                    description += $"\n{_prefix} - {filePath}";
                }

                Fail(katziPackage, null);
                return new CommandResult(false, description);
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

        PrettyPrinter.Print(ErrorLevel.Info, _prefix + "Adding package to database");
        long packageId = PackageDatabase.AddOrUpdatePackage(package);
        if (packageId == -1)
        {
            Fail(katziPackage, package);
            return new CommandResult(false, _prefix + $"Failed to install package: failed to add package to database");
        }

        if (katziPackage.PreInstallScript != null)
        {
            PrettyPrinter.Print(ErrorLevel.Info, _prefix + "Running pre-install script");
            int exitCode = RunScript(katziPackage.PreInstallScript);

            if (exitCode != 0)
            {
                Fail(katziPackage, package);
                return new CommandResult(false, "Failed to run pre-install script");
            }
        }

        PrettyPrinter.Print(ErrorLevel.Info, _prefix + "Copying files: ");
        foreach (var info in fileInfos)
        {
            string resultingFilePath = GetResultingFilePath(info);

            bool overwrite = File.Exists(resultingFilePath) && _force;

            PrettyPrinter.Print(overwrite ? ErrorLevel.Warning : ErrorLevel.Info,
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
                Fail(katziPackage, package);
                return new CommandResult(false, $"Failed to copy file to destination: {ex.Message}");
            }
        }

        if (katziPackage.PostInstallScript != null)
        {
            PrettyPrinter.Print(ErrorLevel.Info, _prefix + "Running post-install script");
            int exitCode = RunScript(katziPackage.PostInstallScript);

            if (exitCode != 0)
            {
                PrettyPrinter.Print(ErrorLevel.Error, _prefix + "Failed to run post-install script");
                Fail(katziPackage, package);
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
                PrettyPrinter.Print(ErrorLevel.Info, prefix + $"  | {e.Data}");
        };

        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data != null)
                PrettyPrinter.Print(ErrorLevel.Error, prefix + $"  | {e.Data}");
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

    private void Fail(KatziPackage katzipackage, Package? package)
    {
        katzipackage.Dispose();

        if (package != null)
            PackageDatabase.RemovePackage(package);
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

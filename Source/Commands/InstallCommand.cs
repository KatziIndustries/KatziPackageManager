using System.ComponentModel.Design;
using System.Diagnostics;
using Katzi.Package;

namespace KatziPackageManager.Commands;

public struct InstallCommand(string packageName, bool force = false, bool reinstall = false) : ICommand
{
    private readonly string _packageName = packageName;
    private readonly bool _force = force;
    private readonly bool _reinstall = reinstall;

    public CommandResult Execute()
    {
        if (!Environment.IsPrivilegedProcess)
        {
            //PrettyPrinter.Print(ErrorLevel.Error, "Installing a package requires root privileges");
            return new CommandResult(false, "Installing a package requires root privileges");
        }

        if (_reinstall)
        {
            UninstallCommand uninstallCommand = new(_packageName);
            CommandResult uninstallResult = uninstallCommand.Execute();
        }

        KatziPackage katziPackage = null!;

        GetCommand getCommand = new(_packageName);
        CommandResult getResult = getCommand.Execute();

        bool installFromKur = false;

        if (getResult.Ok)
        {
            katziPackage = new(getCommand.File!, _packageName);
            installFromKur = true;
        }
        else if (File.Exists(_packageName))
        {
            string path = Path.GetFullPath(_packageName);
            katziPackage = new(path);
        }

        if (katziPackage == null)
        {
            //PrettyPrinter.Print(ErrorLevel.Error, $"Failed to find package '{_packageName}'");
            return new CommandResult(false, $"Failed to find package '{_packageName}'");
        }

        PrettyPrinter.Print(ErrorLevel.Info, $"Installing '{katziPackage.Metadata.Name} {katziPackage.Metadata.Version}'" +
            (installFromKur ? " from kur" : " from local file"));

        Package? existingPackage = PackageDatabase.GetPackage(katziPackage.Metadata.Name);
        if (existingPackage != null)
        {
            if (existingPackage.Version == katziPackage.Metadata.Version)
            {
                Fail(katziPackage, null);
                return new CommandResult(false, $"Package '{katziPackage.Metadata.Name} {katziPackage.Metadata.Version}' has already been installed");
            }
        }

        if (katziPackage.Metadata.Dependencies.Length > 0)
        {
            PrettyPrinter.Print(ErrorLevel.Info, $"Installing dependencies for '{katziPackage.Metadata.Name}'");
            foreach (string dependency in katziPackage.Metadata.Dependencies)
            {
                InstallCommand installCommand = new(dependency, _force, _reinstall);
                CommandResult installResult = installCommand.Execute();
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
                string description = "Installing this package would overwrite the following files(use --force to install anyway):";


                //PrettyPrinter.Print(ErrorLevel.Error, "Installing this package would overwrite the following files (use --force to install anyway):");
                foreach (string filePath in wouldOverwrite)
                {
                    description += $"\n - {filePath}";
                    //PrettyPrinter.Print(ErrorLevel.Info, $" - {filePath}");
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

        PrettyPrinter.Print(ErrorLevel.Info, "Adding package to database");
        long packageId = PackageDatabase.AddPackage(package);
        if (packageId == -1)
        {
            //PrettyPrinter.Print(ErrorLevel.Error, $"Failed to install package: failed to add package to database");
            Fail(katziPackage, package);
            return new CommandResult(false, $"Failed to install package: failed to add package to database");
        }

        if (katziPackage.PreInstallScript != null)
        {
            PrettyPrinter.Print(ErrorLevel.Info, "Running pre-install script");
            int exitCode = RunScript(katziPackage.PreInstallScript);

            if (exitCode != 0)
            {
                //PrettyPrinter.Print(ErrorLevel.Error, "Failed to run pre-install script");
                Fail(katziPackage, package);
                return new CommandResult(false, "Failed to run pre-install script");
            }
        }

        PrettyPrinter.Print(ErrorLevel.Info, "Copying files: ");
        foreach (var info in fileInfos)
        {
            string resultingFilePath = GetResultingFilePath(info);

            bool overwrite = File.Exists(resultingFilePath) && _force;

            PrettyPrinter.Print(overwrite ? ErrorLevel.Warning : ErrorLevel.Info,
                                $" - Copying '{info.FullName}' to '{resultingFilePath}'" + (overwrite ? " (Overwrite)" : ""));

            DirectoryInfo? parent = Directory.GetParent(resultingFilePath);

            if (parent != null)
                Directory.CreateDirectory(parent.FullName);

            try
            {
                File.Copy(info.FullName, resultingFilePath, _force);
            }
            catch (Exception ex)
            {
                //PrettyPrinter.Print(ErrorLevel.Error, "Failed to copy file to destination: ");
                //PrettyPrinter.Print(ErrorLevel.Error, ex.Message);
                Fail(katziPackage, package);
                return new CommandResult(false, $"Failed to copy file to destination: {ex.Message}");
            }
        }

        if (katziPackage.PostInstallScript != null)
        {
            PrettyPrinter.Print(ErrorLevel.Info, "Running post-install script");
            int exitCode = RunScript(katziPackage.PostInstallScript);

            if (exitCode != 0)
            {
                PrettyPrinter.Print(ErrorLevel.Error, "Failed to run post-install script");
                Fail(katziPackage, package);
                return new CommandResult(false, "Failed to run post-install script");
            }
        }

        katziPackage.Dispose();

        return new CommandResult(true, "Package installed succesfully!");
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
        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data != null)
                PrettyPrinter.Print(ErrorLevel.Info, $"  {e.Data}");
        };

        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data != null)
                PrettyPrinter.Print(ErrorLevel.Error, e.Data);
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

# KatziPackageManager

A manager for all your Katzi packages


```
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
```

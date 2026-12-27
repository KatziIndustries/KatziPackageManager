# Katzi Package Manager

`kpm` installs and manages Katzi packages from the kur (the Katzi package repository) or from local `.kpg` files. It can also build and upload packages.

## Installation

### Arch

Download the latest PKGBUILD from releases

```sh
cd /wherever/your/downloads/are
makepkg -si
```

### Debian

Download the latest .deb package from releases

```sh
cd /wherever/your/debian/downloads/are
sudo apt install ./kpm_package_name.deb
```

### Fedora

Download the latest .rpm package from releases

```sh
cd /wherever/your/fedorian/downloads/are
sudo dnf install -y ./kpm_package_name.rpm
```

### Linux installer

This installs the Katzi package manager distro independent

```sh
curl -Ssfl https://katzi.org/kpm.sh | sh
```

### Build from source

Building from source requires the .NET 10 SDK and the native tools needed for .NET AOT publishing on your Linux distribution.

```sh
git clone https://github.com/KatziIndustries/KatziPackageManager.git
cd KatziPackageManager
dotnet publish -c Release
```

The published executable is written to `publish/`. You can run it directly as `./publish/kpm`.

## Quick start

Installing and removing system packages requires root privileges. Prefix these commands with `sudo` when your system uses `sudo`:

```sh
sudo kpm install MyPackage
kpm list
kpm info MyPackage
sudo kpm uninstall MyPackage
```

Install one package per command. Packages can be installed from the kur by name or from a local `.kpg` file:

```sh
sudo kpm install MyPackage
sudo kpm install ./MyPackage.kpg
```

## Commands

| Command | Description |
| --- | --- |
| `kpm install <name-or-file.kpg>` | Install a package from the kur or a local package file. |
| `kpm uninstall <name>` | Remove an installed package. |
| `kpm update` | Update installed packages when newer versions are available. |
| `kpm list` | List installed packages. |
| `kpm list -k` | List packages available in the kur. |
| `kpm info <name>` | Show information about an installed package. |
| `kpm info <name> -k` | Show package information from the kur. |
| `kpm get <name> [-o <directory>]` | Download a package file without installing it. |
| `kpm verify <directory>` | Check a package directory for required files and metadata. |
| `kpm build <directory> [-o <directory>]` | Build a `.kpg` package from a directory. Output defaults to the current directory. |
| `kpm upload <file.kpg>` | Upload a package file to the kur. |
| `kpm --help` | Show command help. |
| `kpm --version` | Show the installed version. |

### Install options

- `-f`, `--force`: overwrite existing files without prompting.
- `-r`, `--reinstall`: remove and install the named package again.

### Uninstall options

- `-f`, `--force`: remove the package even if installed packages depend on it.
- `-d`, `--dependencies`: also attempt to remove its dependencies.

## Build a package

Create a package directory, verify it, then build it. The directory must contain the package metadata and required package layout expected by `kpm`.

```sh
kpm verify ./MyPackage
kpm build ./MyPackage -o ./dist
```

Upload the resulting `.kpg` file to the kur with:

```sh
kpm upload ./dist/MyPackage.kpg
```

## License

Katzi Package Manager is licensed under GPL-3.0-or-later. See [LICENSE](LICENSE).

namespace Katzi.PackageManager.Commands;

public readonly struct CommandResult(bool ok, string description)
{
    public readonly bool Ok = ok;
    public readonly string Description = description;
}

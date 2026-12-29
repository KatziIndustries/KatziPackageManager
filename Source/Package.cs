namespace Katzi.PackageManager;

public class Package
{
    public long Id;
    public required string Name;
    public required string Description;
    public required string Version;
    public string? Url;
    public required long Type;
    public required string[] Dependencies;
    public required string[] Files;
}

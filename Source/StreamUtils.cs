namespace Katzi.PackageManager;

internal static class StreamUtils
{
    public static string ReadString(Stream stream)
    {
        stream.Position = 0;
        StreamReader reader = new(stream);
        return reader.ReadToEnd();
    }
}

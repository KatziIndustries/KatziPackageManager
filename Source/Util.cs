using System.Text;
using Katzi.Package;

public static class Util
{
    public static string ReadStream(Stream stream)
    {
        stream.Position = 0;
        using StreamReader reader = new(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    public static string MetadataToString(Metadata metadata)
    {
        string data =
        $"""
        {metadata.Name} {metadata.Version}: 
         Description: {metadata.Description}
         Type: {metadata.Type}
         Url: {metadata.Url}
        """;

        if (metadata.Dependencies.Length > 0)
        {
            data += "\nDependencies:";
            foreach (string dependency in metadata.Dependencies)
            {
                data += $"\n - {dependency}";
            }
        }
        else data += "\nPackage has no dependencies";

        return data;
    }
}

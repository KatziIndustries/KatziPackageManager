using System.Net;
using System.Net.Http.Headers;

namespace Katzi.PackageManager.Commands;

public struct UploadCommand(string packagePath) : ICommand
{
    public readonly string PackagePath = packagePath;

    public CommandResult Execute(PackageDatabase database, Action<CommandLog>? log = null)
    {
        if (!File.Exists(PackagePath))
        {
            return new CommandResult(false, $"Failed to find package '{PackagePath}'");
        }

        HttpClient client = new();

        string name = Path.GetFileNameWithoutExtension(PackagePath);

        MultipartFormDataContent form = new();

        FileStream stream = File.OpenRead(PackagePath);
        StreamContent content = new(stream);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

        form.Add(content, "file", name);

        HttpResponseMessage response = client.PostAsync($"https://kur.katzi.org/api/upload/{name}", form).Result;

        if (response.StatusCode != HttpStatusCode.OK)
            return new CommandResult(false, $"Failed to upload package" + (" " + response != null ? " " + $"{(int?)response.StatusCode} {response.StatusCode}" : ""));

        content.Dispose();
        stream.Dispose();

        return new CommandResult(true, "Succesfully uploaded package!");
    }
}

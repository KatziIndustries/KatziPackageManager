using System.Net;
using System.Net.Http.Headers;
using KatziPackageManager.Commands;

public struct UploadCommand(string packagePath) : ICommand
{
    public readonly string PackagePath = packagePath;

    public bool Ok { get; set; }

    public HttpResponseMessage? Response { get; private set; }

    public void Execute()
    {
        if (!File.Exists(PackagePath))
        {
            PrettyPrinter.Print(ErrorLevel.Error, $"Failed to find package '{PackagePath}'");
            return;
        }

        HttpClient client = new();

        string name = Path.GetFileNameWithoutExtension(PackagePath);

        MultipartFormDataContent form = new();

        FileStream stream = File.OpenRead(PackagePath);
        StreamContent content = new(stream);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

        form.Add(content, "file", name);

        Response = client.PostAsync($"https://kur.katzi.org/api/upload/{name}", form).Result;

        if (Response.StatusCode == HttpStatusCode.OK)
            Ok = true;

        content.Dispose();
        stream.Dispose();
    }
}

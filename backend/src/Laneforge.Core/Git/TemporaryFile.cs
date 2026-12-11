using System.Text;

namespace Laneforge.Core.Git;

internal sealed class TemporaryFile : IDisposable
{
    private TemporaryFile(string path)
    {
        Path = path;
    }

    public string Path { get; }

    public static TemporaryFile Create(string content)
    {
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"laneforge-{Guid.NewGuid():N}.tmp");
        File.WriteAllText(path, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        return new TemporaryFile(path);
    }

    public void Dispose()
    {
        try
        {
            File.Delete(Path);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}

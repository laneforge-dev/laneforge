using Laneforge.Agents.Abstraction.Media;

namespace Laneforge.Agents.Common.Media;

internal sealed class FileSystemAgentMediaFiles : IAgentMediaFiles
{
    public static FileSystemAgentMediaFiles Instance { get; } = new();

    public bool IsFile(string path)
    {
        try
        {
            return File.Exists(path) && !File.GetAttributes(path).HasFlag(FileAttributes.Directory);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }

    public byte[]? TryReadAllBytes(string path)
    {
        try
        {
            return IsFile(path) ? File.ReadAllBytes(path) : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }
}

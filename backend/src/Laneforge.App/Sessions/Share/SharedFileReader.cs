using Laneforge.Agents.Models.Events;

namespace Laneforge.App.Sessions.Share;

internal static class SharedFileReader
{
    private const int SignatureLength = 12;

    public static async Task<AgentMediaCapture> ReadAsync(string path, string? caption, string home, IReadOnlyList<string?> baseDirectories, CancellationToken cancellationToken)
    {
        var fullPath = Resolve(path.Trim(), home, baseDirectories);
        if (Directory.Exists(fullPath))
        {
            throw new SharedFileNotRegularException(fullPath);
        }

        if (!File.Exists(fullPath))
        {
            throw new ShareFileNotFoundException($"No file exists at '{fullPath}'.", ShareFileProblem.Missing, fullPath);
        }

        var name = Path.GetFileName(fullPath);
        try
        {
            return await DetectImageAsync(fullPath, cancellationToken) is { } imageType
                ? new AgentMediaCapture(AgentMediaKind.Image, AgentMediaSources.Sent, name, imageType, await File.ReadAllBytesAsync(fullPath, cancellationToken), null, caption, null)
                : new AgentMediaCapture(AgentMediaKind.File, AgentMediaSources.Sent, name, SharedFileMediaTypes.Of(name), ReadOnlyMemory<byte>.Empty, fullPath, caption, null);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new ShareFileNotFoundException($"'{fullPath}' could not be read: {exception.Message}", ShareFileProblem.Unreadable, fullPath, exception.Message);
        }
    }

    private static string Resolve(string path, string home, IReadOnlyList<string?> baseDirectories)
    {
        if (path == "~" || path.StartsWith("~/", StringComparison.Ordinal) || path.StartsWith("~\\", StringComparison.Ordinal))
        {
            path = Path.Join(home, path[1..].TrimStart('/', '\\'));
        }

        if (Path.IsPathFullyQualified(path))
        {
            return Path.GetFullPath(path);
        }

        foreach (var directory in baseDirectories)
        {
            if (directory is { Length: > 0 } && Path.IsPathFullyQualified(directory))
            {
                return Path.GetFullPath(path, directory);
            }
        }

        throw new ShareFileNotFoundException($"'{path}' is relative and the session folder is unknown. Pass an absolute path.", ShareFileProblem.FolderUnknown, path);
    }

    private static async Task<string?> DetectImageAsync(string path, CancellationToken cancellationToken)
    {
        var header = new byte[SignatureLength];
        await using var stream = File.OpenRead(path);
        var length = await stream.ReadAtLeastAsync(header, SignatureLength, false, cancellationToken);
        return header.AsSpan(0, length) switch
        {
            [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, ..] => "image/png",
            [0xFF, 0xD8, 0xFF, ..] => "image/jpeg",
            [0x47, 0x49, 0x46, 0x38, 0x37 or 0x39, 0x61, ..] => "image/gif",
            [0x52, 0x49, 0x46, 0x46, _, _, _, _, 0x57, 0x45, 0x42, 0x50] => "image/webp",
            _ => null
        };
    }
}

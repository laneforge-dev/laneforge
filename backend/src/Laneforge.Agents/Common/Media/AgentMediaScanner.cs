using Laneforge.Agents.Abstraction.Media;

namespace Laneforge.Agents.Common.Media;

internal sealed class AgentMediaScanner(IAgentMediaFiles? files = null)
{
    private static readonly StringComparison PathComparison = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
        ? StringComparison.OrdinalIgnoreCase
        : StringComparison.Ordinal;

    private const int MaxWrittenInCwd = 512;

    private readonly IAgentMediaFiles _files = files ?? FileSystemAgentMediaFiles.Instance;
    private readonly HashSet<string> _writtenInCwd = new(PathComparison == StringComparison.Ordinal ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase);

    public string? Cwd { get; set; }

    public IReadOnlyList<AgentMediaCapture> Mentioned(string? text)
    {
        var mentions = MediaPathDetector.Detect(text);
        if (mentions.Count == 0)
        {
            return [];
        }

        List<AgentMediaCapture> captures = [];
        HashSet<string> seen = new(PathComparison == StringComparison.Ordinal ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase);
        foreach (var mention in mentions)
        {
            if (Resolve(mention.Path) is { } path && seen.Add(path) && _files.IsFile(path))
            {
                captures.Add(MediaCaptures.File(
                    MediaFileTypes.KindOf(path),
                    _writtenInCwd.Contains(path) ? AgentMediaSources.Written : AgentMediaSources.Mentioned,
                    Path.GetFileName(path),
                    MediaFileTypes.ImageTypeOf(path),
                    path,
                    mention.Line));
            }
        }

        return captures.Count > 0 ? captures : [];
    }

    public AgentMediaCapture? Written(string? rawPath)
    {
        if (Cwd is not { Length: > 0 } cwd || rawPath is not { Length: > 0 } || Resolve(rawPath) is not { } path)
        {
            return null;
        }

        if (IsSameOrUnder(path, cwd))
        {
            RememberWrittenInCwd(path);
            return null;
        }

        return MediaCaptures.File(
            MediaFileTypes.KindOf(path),
            AgentMediaSources.Written,
            Path.GetFileName(path),
            MediaFileTypes.ImageTypeOf(path),
            path);
    }

    public AgentMediaCapture? ImageFile(string? rawPath, AgentMediaSources source, string? caption = null)
    {
        if (rawPath is not { Length: > 0 } || Resolve(rawPath) is not { } path || _files.TryReadAllBytes(path) is not { Length: > 0 } content)
        {
            return null;
        }

        return MediaCaptures.Bytes(
            source,
            Path.GetFileName(path),
            MediaFileTypes.Sniff(content) ?? MediaFileTypes.ImageTypeOf(path) ?? "image/png",
            content,
            caption);
    }

    public string? Resolve(string rawPath)
    {
        var path = rawPath.Trim();
        if (path.Length == 0)
        {
            return null;
        }

        try
        {
            if (path.StartsWith("~/", StringComparison.Ordinal) || path.StartsWith("~\\", StringComparison.Ordinal))
            {
                path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), path[2..]);
            }

            if (Path.IsPathFullyQualified(path))
            {
                return Path.GetFullPath(path);
            }

            if (Path.IsPathRooted(path) || IsForeignAbsolute(path) || Cwd is not { Length: > 0 } cwd || !Path.IsPathFullyQualified(cwd))
            {
                return null;
            }

            return Path.GetFullPath(Path.Combine(cwd, path));
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    private void RememberWrittenInCwd(string path)
    {
        if (_writtenInCwd.Count >= MaxWrittenInCwd)
        {
            _writtenInCwd.Clear();
        }

        _writtenInCwd.Add(path);
    }

    private static bool IsSameOrUnder(string path, string root)
    {
        var normalizedRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        var normalizedPath = Path.TrimEndingDirectorySeparator(path);
        if (string.Equals(normalizedPath, normalizedRoot, PathComparison))
        {
            return true;
        }

        return normalizedPath.Length > normalizedRoot.Length
               && normalizedPath.StartsWith(normalizedRoot, PathComparison)
               && (normalizedPath[normalizedRoot.Length] == Path.DirectorySeparatorChar || normalizedPath[normalizedRoot.Length] == Path.AltDirectorySeparatorChar);
    }

    private static bool IsForeignAbsolute(string path) =>
        path.StartsWith('/') || path.StartsWith('\\') || (path.Length >= 2 && char.IsAsciiLetter(path[0]) && path[1] == ':');
}

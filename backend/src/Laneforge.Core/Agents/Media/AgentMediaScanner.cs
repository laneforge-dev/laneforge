using Laneforge.Core.Common.FileSystem;
using Laneforge.Core.Media.Models;

namespace Laneforge.Core.Agents.Media;

internal sealed class AgentMediaScanner(IAgentMediaFiles? files = null, IPathRules? pathRules = null)
{
    private readonly IAgentMediaFiles _files = files ?? FileSystemAgentMediaFiles.Instance;
    private readonly IPathRules _pathRules = pathRules ?? DefaultPathRules();

    public string? Cwd { get; set; }

    public IReadOnlyList<MediaCapture>? Mentioned(string? text)
    {
        List<MediaCapture> captures = [];
        HashSet<string> seen = new(_pathRules.Comparison == StringComparison.Ordinal ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase);
        foreach (var mention in MediaPathDetector.Detect(text))
        {
            if (Resolve(mention.Path) is { } path && seen.Add(path) && _files.IsFile(path))
            {
                captures.Add(new MediaCapture(
                    MediaFileTypes.KindOf(path),
                    MediaSources.Mentioned,
                    Path.GetFileName(path),
                    MediaFileTypes.ImageTypeOf(path),
                    Path: path,
                    Line: mention.Line));
            }
        }

        return captures.Count > 0 ? captures : null;
    }

    public MediaCapture? Written(string? rawPath)
    {
        if (Cwd is not { Length: > 0 } cwd || rawPath is not { Length: > 0 } || Resolve(rawPath) is not { } path || _pathRules.IsSameOrUnder(path, cwd))
        {
            return null;
        }

        return new MediaCapture(
            MediaFileTypes.KindOf(path),
            MediaSources.Written,
            Path.GetFileName(path),
            MediaFileTypes.ImageTypeOf(path),
            Path: path);
    }

    public MediaCapture? ImageFile(string? rawPath, MediaSources source, string? caption = null)
    {
        if (rawPath is not { Length: > 0 } || Resolve(rawPath) is not { } path || _files.TryReadAllBytes(path) is not { Length: > 0 } content)
        {
            return null;
        }

        return new MediaCapture(
            MediaKind.Image,
            source,
            Path.GetFileName(path),
            MediaFileTypes.Sniff(content) ?? MediaFileTypes.ImageTypeOf(path) ?? "image/png",
            content,
            Caption: caption);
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

    private static bool IsForeignAbsolute(string path) =>
        path.StartsWith('/') || path.StartsWith('\\') || (path.Length >= 2 && char.IsAsciiLetter(path[0]) && path[1] == ':');

    private static IPathRules DefaultPathRules() =>
        OperatingSystem.IsWindows() ? new WindowsPathRules() : new UnixPathRules();
}

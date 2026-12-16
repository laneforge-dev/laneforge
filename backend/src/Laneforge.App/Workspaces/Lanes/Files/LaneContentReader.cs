using Laneforge.App.Runtime.CacheKeys;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Models.History;

namespace Laneforge.App.Workspaces.Lanes.Files;

[SingletonService]
internal sealed class LaneContentReader(IGit git, IRuntimeCaches caches)
{
    public async Task<LaneFileContent?> ReadCommitAsync(string repositoryPath, string commit, string path, CancellationToken cancellationToken)
    {
        var key = new LaneContentKey(LaneContentKind.Commit, commit, path);
        if (caches.TryGet<LaneContentKey, LaneFileContent>(key, out var cached))
        {
            return cached;
        }

        using var content = await git.In(repositoryPath).ShowAsync(commit, path, GitShowOptions.Default, cancellationToken);
        if (content is null)
        {
            return null;
        }

        var file = LaneFileContent.FromGit(content);
        caches.Set(key, file);
        return file;
    }

    public async Task<LaneFileContent?> ReadWorktreeAsync(string worktreePath, string relativePath, CancellationToken cancellationToken)
    {
        var fullPath = SafePath(worktreePath, relativePath);
        if (fullPath is null)
        {
            return null;
        }

        var info = new FileInfo(fullPath);
        if (!info.Exists)
        {
            return null;
        }

        var stamp = new LaneFileStamp(info.LastWriteTimeUtc, info.Length);
        var key = new LaneContentKey(LaneContentKind.Worktree, "", fullPath);
        if (caches.TryGet<LaneContentKey, LaneFileContent>(key, out var cached) && cached.Stamp == stamp)
        {
            return cached;
        }

        var file = info.Length > LaneFileContent.MaximumLength
            ? new LaneFileContent(null, false, true, stamp)
            : LaneFileContent.FromBytes(await File.ReadAllBytesAsync(fullPath, cancellationToken), stamp);
        caches.Set(key, file);
        return file;
    }

    private static string? SafePath(string worktreePath, string relativePath)
    {
        var root = Path.GetFullPath(worktreePath);
        var fullPath = Path.GetFullPath(Path.Combine(root, relativePath));
        if (!Directory.Exists(root)
            || (File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0
            || !fullPath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            return null;
        }

        var current = root;
        foreach (var segment in Path.GetRelativePath(root, fullPath).Split(Path.DirectorySeparatorChar))
        {
            current = Path.Combine(current, segment);
            if ((File.Exists(current) || Directory.Exists(current)) && (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
            {
                return null;
            }
        }

        return fullPath;
    }
}

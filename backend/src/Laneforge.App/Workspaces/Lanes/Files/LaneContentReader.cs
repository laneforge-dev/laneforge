using Laneforge.App.Runtime.CacheKeys;
using Laneforge.Common.Abstraction.Memory;
using Microsoft.Win32.SafeHandles;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Models.History;

namespace Laneforge.App.Workspaces.Lanes.Files;

[SingletonService]
internal sealed class LaneContentReader(IGit git, IRuntimeCaches caches, IBufferPool buffers)
{
    private const int ReadChunkLength = 64 * 1024;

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
            : await ReadSmallFileAsync(fullPath, stamp, cancellationToken);
        if (file is null)
        {
            return null;
        }

        caches.Set(key, file);
        return file;
    }

    private async Task<LaneFileContent?> ReadSmallFileAsync(string fullPath, LaneFileStamp stamp, CancellationToken cancellationToken)
    {
        SafeFileHandle handle;
        try
        {
            handle = File.OpenHandle(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, FileOptions.Asynchronous);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }

        using (handle)
        {
            var length = RandomAccess.GetLength(handle);
            if (length > LaneFileContent.MaximumLength)
            {
                return new LaneFileContent(null, false, true, stamp);
            }

            using var buffer = buffers.Rent<byte>((int)Math.Min(length, LaneFileContent.BinaryProbeLength));
            var probed = await ReadAsync(handle, buffer, 0, LaneFileContent.BinaryProbeLength, cancellationToken);
            if (buffer.WrittenSpan.Contains((byte)0))
            {
                return new LaneFileContent(null, true, false, stamp);
            }

            if (probed == LaneFileContent.BinaryProbeLength)
            {
                await ReadAsync(handle, buffer, probed, LaneFileContent.MaximumLength + 1 - probed, cancellationToken);
            }

            return LaneFileContent.FromBytes(buffer.WrittenSpan, stamp);
        }
    }

    private static async Task<int> ReadAsync(SafeFileHandle handle, IPooledBuffer<byte> buffer, long offset, int maximum, CancellationToken cancellationToken)
    {
        var total = 0;
        while (total < maximum)
        {
            var target = buffer.GetMemory(Math.Min(ReadChunkLength, maximum - total));
            var read = await RandomAccess.ReadAsync(handle, target[..Math.Min(target.Length, maximum - total)], offset + total, cancellationToken);
            if (read == 0)
            {
                break;
            }

            buffer.Advance(read);
            total += read;
        }

        return total;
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

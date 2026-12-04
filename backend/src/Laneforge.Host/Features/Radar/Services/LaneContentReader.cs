using Laneforge.Core.Git;
using Laneforge.Host.Abstraction.Radar;

namespace Laneforge.Host.Features.Radar.Services;

[SingletonService]
internal sealed class LaneContentReader(IGitRepositoryReader gitReader, ILaneContentCache cache)
{
    public Task<string> GetMergeBaseAsync(
        string repositoryPath,
        string baseCommit,
        string headCommit,
        CancellationToken cancellationToken) =>
        cache.GetMergeBaseAsync(
            repositoryPath,
            baseCommit,
            headCommit,
            token => gitReader.GetMergeBaseAsync(repositoryPath, baseCommit, headCommit, token),
            cancellationToken);

    public Task<string?> ReadFileAtCommitAsync(
        string repositoryPath,
        string commit,
        string path,
        CancellationToken cancellationToken) =>
        cache.GetCommittedFileAsync(
            repositoryPath,
            commit,
            path,
            token => gitReader.ReadFileAtCommitAsync(repositoryPath, commit, path, token),
            cancellationToken);

    public Task<IReadOnlyList<string>?> GetCommitParentsAsync(
        string repositoryPath,
        string commit,
        CancellationToken cancellationToken) =>
        cache.GetCommitParentsAsync(
            repositoryPath,
            commit,
            token => gitReader.GetCommitParentsAsync(repositoryPath, commit, token),
            cancellationToken);

    public async Task<string?> ReadWorktreeFileAsync(string worktreePath, string relativePath, CancellationToken cancellationToken)
    {
        var root = Path.GetFullPath(worktreePath);
        var fullPath = Path.GetFullPath(Path.Combine(root, relativePath));
        if (!Directory.Exists(root)
            || (File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0
            || !fullPath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            return null;
        }

        var currentPath = root;
        foreach (var segment in Path.GetRelativePath(root, fullPath).Split(Path.DirectorySeparatorChar))
        {
            currentPath = Path.Combine(currentPath, segment);
            if ((File.Exists(currentPath) || Directory.Exists(currentPath))
                && (File.GetAttributes(currentPath) & FileAttributes.ReparsePoint) != 0)
            {
                return null;
            }
        }

        return await cache.GetWorktreeFileAsync(
            fullPath,
            async token => File.Exists(fullPath) ? await File.ReadAllTextAsync(fullPath, token) : null,
            cancellationToken);
    }
}

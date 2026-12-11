using Laneforge.Core.Git.Exceptions;

namespace Laneforge.Core.Git;

[SingletonService]
internal sealed class RepositoryDiscovery(IGitRepositoryReader gitReader, RepositoryLocator locator, IPathRules pathRules)
{
    public const int MaxDepth = 3;

    private const int MaxParallelReads = 8;
    private const string GitFolder = ".git";
    private const string RootRelativePath = ".";

    private static readonly HashSet<string> SkippedFolders = new(StringComparer.OrdinalIgnoreCase) { "node_modules" };

    private static readonly EnumerationOptions ChildFolders = new()
    {
        IgnoreInaccessible = true,
        RecurseSubdirectories = false,
        AttributesToSkip = FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint
    };

    public async Task<IReadOnlyList<DiscoveredRepository>> DiscoverAsync(string folder, CancellationToken cancellationToken)
    {
        if (!Directory.Exists(folder))
        {
            throw new RepositoryFolderNotFoundException(folder);
        }

        var folders = await Task.Run(() => FindRepositoryFolders(folder, cancellationToken), cancellationToken);
        var repositories = new DiscoveredRepository?[folders.Count];
        await Parallel.ForEachAsync(
            Enumerable.Range(0, folders.Count),
            new ParallelOptions { MaxDegreeOfParallelism = MaxParallelReads, CancellationToken = cancellationToken },
            async (index, token) => repositories[index] = await ReadAsync(folders[index].Path, folders[index].RelativePath, token));

        return
        [
            .. repositories
                .OfType<DiscoveredRepository>()
                .DistinctBy(repository => repository.Path, StringComparer.FromComparison(pathRules.Comparison))
                .OrderBy(repository => repository.RelativePath, StringComparer.OrdinalIgnoreCase)
        ];
    }

    private static List<(string Path, string RelativePath)> FindRepositoryFolders(string root, CancellationToken cancellationToken)
    {
        List<(string Path, string RelativePath)> found = [];
        var pending = new Queue<(string Path, string RelativePath, int Depth)>([(root, RootRelativePath, 0)]);
        while (pending.TryDequeue(out var current))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var gitPath = Path.Combine(current.Path, GitFolder);
            if (Directory.Exists(gitPath))
            {
                found.Add((current.Path, current.RelativePath));
                continue;
            }

            if (File.Exists(gitPath) || current.Depth == MaxDepth)
            {
                continue;
            }

            foreach (var child in ChildrenOf(current.Path))
            {
                var name = Path.GetFileName(child);
                pending.Enqueue((child, current.Depth == 0 ? name : Path.Join(current.RelativePath, name), current.Depth + 1));
            }
        }

        return found;
    }

    private static IEnumerable<string> ChildrenOf(string folder)
    {
        try
        {
            return
            [
                .. Directory.EnumerateDirectories(folder, "*", ChildFolders)
                    .Where(child => Path.GetFileName(child) is var name && !name.StartsWith('.') && !SkippedFolders.Contains(name))
            ];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private async Task<DiscoveredRepository?> ReadAsync(string folder, string relativePath, CancellationToken cancellationToken)
    {
        try
        {
            var path = await gitReader.FindWorktreeRootAsync(folder, cancellationToken);
            if (path is null)
            {
                return null;
            }

            return new DiscoveredRepository(
                path,
                relativePath,
                await gitReader.GetCurrentBranchAsync(path, cancellationToken),
                await gitReader.GetLastCommitDateAsync(path, cancellationToken),
                await locator.FindDefaultBaseBranchAsync(path, cancellationToken));
        }
        catch (Exception exception) when (exception is GitCommandException or IOException)
        {
            return new DiscoveredRepository(pathRules.Normalize(folder), relativePath, null, null, null);
        }
    }
}

namespace Laneforge.Git.Repositories;

[SingletonService]
internal sealed class GitRepositoryLocks(GitDirectories directories, IPathRules pathRules, IRuntimeFactory runtime)
{
    private readonly IKeyedLock<string> _locks = runtime.CreateLock(pathRules.PathComparer);

    public async ValueTask<KeyedLockLease> AcquireAsync(string path, CancellationToken cancellationToken)
    {
        var directoriesInfo = await directories.ResolveAsync(path, cancellationToken);
        return await _locks.AcquireAsync(directoriesInfo.CommonDirectory, cancellationToken);
    }
}

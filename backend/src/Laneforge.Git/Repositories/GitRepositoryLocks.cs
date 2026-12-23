using Laneforge.Git.Runtime;

namespace Laneforge.Git.Repositories;

[SingletonService]
internal sealed class GitRepositoryLocks(GitDirectories directories, IPathRules pathRules, IRuntimeLocks locks)
{
    public async ValueTask<KeyedLockLease> AcquireAsync(string path, CancellationToken cancellationToken)
    {
        var resolved = await directories.ResolveAsync(path, cancellationToken);
        return await locks.AcquireAsync(new GitRepositoryLock(pathRules.Key(resolved.CommonDirectory)), cancellationToken);
    }
}

using Laneforge.Core.Git;
using Laneforge.Core.Lanes.Exceptions;
using Laneforge.Core.Lanes.Options;
using Laneforge.Core.Store.Exceptions;
using Laneforge.Core.Store.Queries;

namespace Laneforge.Core.Lanes;

[SingletonService]
internal sealed class LaneManager(
    IGitWorktreeManager worktreeManager,
    IGitRepositoryReader gitReader,
    ILaneforgeDatabase database,
    IOptions<LaneOptions> options,
    TimeProvider timeProvider)
{
    public Task<StoredLane> CreateAsync(StoredRepository repository, string name, CancellationToken cancellationToken) =>
        CreateAsync(repository, name, repository.BaseBranch, cancellationToken);

    public async Task<StoredLane> CreateAsync(
        StoredRepository repository,
        string name,
        string startPoint,
        CancellationToken cancellationToken)
    {
        if (!LaneNameRules.IsValid(name))
        {
            throw new InvalidLaneNameException(name);
        }

        var branch = options.Value.BranchPrefix + name;
        var repositoryFolder = $"{repository.Name}-{repository.Id:N}";
        var worktreePath = Path.Combine(Path.GetFullPath(options.Value.WorktreeRoot), repositoryFolder, name);

        if (await database.Lanes.AnyAsync(lane => lane.RepositoryId == repository.Id && lane.Name == name, cancellationToken)
            || Directory.Exists(worktreePath)
            || await gitReader.FindBranchCommitAsync(repository.Path, branch, cancellationToken) is not null)
        {
            throw new LaneAlreadyExistsException(repository.Id, name);
        }

        var createdPath = await worktreeManager.CreateAsync(
            repository.Path,
            worktreePath,
            branch,
            startPoint,
            cancellationToken);

        try
        {
            var forkCommit = await gitReader.FindBranchCommitAsync(repository.Path, branch, cancellationToken);
            var lane = new StoredLane(Guid.NewGuid(), repository.Id, name, branch, createdPath, timeProvider.GetUtcNow(), forkCommit);
            database.Lanes.Add(lane);
            await database.SaveChangesAsync(cancellationToken);
            return lane;
        }
        catch (StoreConflictException)
        {
            await worktreeManager.RemoveAsync(repository.Path, createdPath, force: true, CancellationToken.None);
            await worktreeManager.DeleteBranchAsync(repository.Path, branch, force: true, CancellationToken.None);
            throw new LaneAlreadyExistsException(repository.Id, name);
        }
        catch
        {
            await worktreeManager.RemoveAsync(repository.Path, createdPath, force: true, CancellationToken.None);
            await worktreeManager.DeleteBranchAsync(repository.Path, branch, force: true, CancellationToken.None);
            throw;
        }
    }

    public async Task RemoveAsync(StoredRepository repository, StoredLane lane, CancellationToken cancellationToken)
    {
        await worktreeManager.RemoveAsync(repository.Path, lane.WorktreePath, force: true, cancellationToken);
        await worktreeManager.DeleteBranchAsync(repository.Path, lane.Branch, force: true, cancellationToken);
        database.Lanes.Remove(lane);
        await database.SaveChangesAsync(cancellationToken);
    }
}

using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Mappers;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Workspaces.Radar;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Exceptions;
using Laneforge.Git.Models.Repositories;
using Mediator;

namespace Laneforge.App.Workspaces.Repositories.Initialize;

internal sealed class InitializeRepositoryHandler(
    IUnitOfWorkFactory unitOfWork,
    IRuntimeLocks locks,
    IPathRules paths,
    RadarSignals radar,
    TimeProvider time) : ICommandHandler<InitializeRepositoryCommand, RepositoryContract>
{
    private const string InitialCommitMessage = "Initial commit";

    public async ValueTask<RepositoryContract> Handle(InitializeRepositoryCommand command, CancellationToken cancellationToken)
    {
        var path = Path.TrimEndingDirectorySeparator(command.Path);
        if (!Directory.Exists(path))
        {
            throw new RepositoryFolderNotFoundException(path);
        }

        using var lease = await locks.AcquireAsync(new RepositoryRegistrationLock(paths.Key(path)), cancellationToken);
        await using var work = unitOfWork.Begin();
        var initialized = await work.Git.InitAsync(path, InitialCommitMessage, cancellationToken);
        var registration = await RepositoryRegistration.AddAsync(work, new GitRepositoryLocation(initialized.Path, initialized.Branch), time.GetUtcNow(), cancellationToken);
        await work.CommitAsync(cancellationToken);
        radar.Request(registration.Repository.Id);
        return Mapper.Map(registration.Repository, registration.MainLaneId);
    }
}

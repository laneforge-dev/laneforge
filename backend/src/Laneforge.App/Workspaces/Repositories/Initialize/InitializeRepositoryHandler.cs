using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Workspaces.Radar;
using Laneforge.App.Workspaces.Repositories.Mapping;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Exceptions;
using Laneforge.Git.Models.Repositories;
using Mediator;

namespace Laneforge.App.Workspaces.Repositories.Initialize;

internal sealed class InitializeRepositoryHandler(
    IUnitOfWorkFactory unitOfWork,
    RepositoryLocks locks,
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

        using var lease = await locks.Register.AcquireAsync(path, cancellationToken);
        await using var work = unitOfWork.Begin();
        var initialized = await work.Git.InitAsync(path, InitialCommitMessage, cancellationToken);
        var registration = await RepositoryRegistration.AddAsync(work, new GitRepositoryLocation(initialized.Path, initialized.Branch), time.GetUtcNow(), cancellationToken);
        await work.CommitAsync(cancellationToken);
        radar.Request(registration.Repository.Id);
        return RepositoryMapper.ToContract(registration.Repository, registration.MainLaneId);
    }
}

using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Mappers;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Workspaces.Radar;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Git.Abstraction;
using Mediator;

namespace Laneforge.App.Workspaces.Repositories.Register;

internal sealed class RegisterRepositoryHandler(
    IGit git,
    IUnitOfWorkFactory unitOfWork,
    IRuntimeLocks locks,
    IPathRules paths,
    RadarSignals radar,
    TimeProvider time) : ICommandHandler<RegisterRepositoryCommand, RegisterRepositoryResult>
{
    public async ValueTask<RegisterRepositoryResult> Handle(RegisterRepositoryCommand command, CancellationToken cancellationToken)
    {
        var location = await git.LocateAsync(command.Path, command.BaseBranch?.Trim(), cancellationToken);
        using var lease = await locks.AcquireAsync(new RepositoryRegistrationLock(paths.Key(location.MainWorktreePath)), cancellationToken);
        await using var work = unitOfWork.Begin();
        var registration = await RepositoryRegistration.AddAsync(work, location, time.GetUtcNow(), cancellationToken);
        await work.CommitAsync(cancellationToken);
        if (registration.Added)
        {
            radar.Request(registration.Repository.Id);
        }

        return new RegisterRepositoryResult(Mapper.Map(registration.Repository, registration.MainLaneId), registration.Added);
    }
}

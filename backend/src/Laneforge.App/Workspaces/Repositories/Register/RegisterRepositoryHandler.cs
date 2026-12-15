using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Workspaces.Radar;
using Laneforge.App.Workspaces.Repositories.Mapping;
using Laneforge.Git.Abstraction;
using Mediator;

namespace Laneforge.App.Workspaces.Repositories.Register;

internal sealed class RegisterRepositoryHandler(
    IGit git,
    IUnitOfWorkFactory unitOfWork,
    RepositoryLocks locks,
    RadarSignals radar,
    TimeProvider time) : ICommandHandler<RegisterRepositoryCommand, RegisterRepositoryResult>
{
    public async ValueTask<RegisterRepositoryResult> Handle(RegisterRepositoryCommand command, CancellationToken cancellationToken)
    {
        var location = await git.LocateAsync(command.Path, command.BaseBranch?.Trim(), cancellationToken);
        using var lease = await locks.Register.AcquireAsync(location.MainWorktreePath, cancellationToken);
        await using var work = unitOfWork.Begin();
        var registration = await RepositoryRegistration.AddAsync(work, location, time.GetUtcNow(), cancellationToken);
        await work.CommitAsync(cancellationToken);
        if (registration.Added)
        {
            radar.Request(registration.Repository.Id);
        }

        return new RegisterRepositoryResult(RepositoryMapper.ToContract(registration.Repository, registration.MainLaneId), registration.Added);
    }
}

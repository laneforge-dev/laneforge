using Laneforge.App.Abstraction.Events;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Events;
using Laneforge.App.Jobs;
using Laneforge.App.Persistence.Connections;
using Laneforge.App.Persistence.Operations;
using Laneforge.Git.Abstraction;

namespace Laneforge.App.Persistence.UnitOfWork;

[ScopedService(typeof(IUnitOfWorkFactory))]
internal sealed class UnitOfWorkFactory(
    LaneforgeConnectionPool pool,
    IGit git,
    OperationStore operations,
    OperationExecutor executor,
    ActiveOperations active,
    IClientEventPublisher clientEvents,
    EventDispatcher dispatcher,
    JobTrigger<OperationRecovery> recovery,
    TimeProvider time,
    ILogger<UnitOfWork> logger) : IUnitOfWorkFactory
{
    public IUnitOfWork Begin() =>
        new UnitOfWork(pool, git, operations, executor, active, clientEvents, dispatcher, recovery, time, logger);
}

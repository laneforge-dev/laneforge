using Laneforge.App.Abstraction.Events;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Events;
using Laneforge.App.Jobs;
using Laneforge.App.Metrics;
using Laneforge.App.Persistence.Connections;
using Laneforge.App.Persistence.Errors;
using Laneforge.App.Persistence.Operations;
using Laneforge.App.Persistence.Store;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Abstraction.Transactions;
using SQLite.Framework.Exceptions;

namespace Laneforge.App.Persistence.UnitOfWork;

internal sealed partial class UnitOfWork(
    LaneforgeConnectionPool pool,
    IGit git,
    OperationStore operations,
    OperationExecutor executor,
    ActiveOperations active,
    IClientEventPublisher clientEvents,
    EventDispatcher dispatcher,
    JobTrigger<OperationRecovery> recovery,
    TimeProvider time,
    ILogger<UnitOfWork> logger) : IUnitOfWork
{
    private readonly StoreChanges _changes = new(readOnly: false);
    private readonly EventCollection _events = new();
    private LaneforgeConnection? _connection;
    private LaneforgeStore? _store;
    private OperationJournal? _journal;
    private IGitTransaction? _git;
    private UnitOfWorkState _state;

    public ILaneforgeStore Store => _store ??= new LaneforgeStore(Connection, _changes);

    public IGitTransaction Git => _git ??= git.BeginTransaction(Journal);

    public IEventCollection Events => _events;

    private LaneforgeConnection Connection
    {
        get
        {
            ObjectDisposedException.ThrowIf(_state == UnitOfWorkState.Disposed, this);
            return _connection ??= pool.Rent();
        }
    }

    private OperationJournal Journal => _journal ??= new OperationJournal(operations, Connection, active, time);

    private Guid? StartedOperation => _journal is { Started: true } journal ? journal.Operation.Value : null;

    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        if (_state != UnitOfWorkState.Open)
        {
            throw new InvalidOperationException("The unit of work is not open.");
        }

        var operationId = StartedOperation;
        try
        {
            StoreCommit.Run(Connection, _changes, operations, operationId, _journal?.Finalizers ?? [], time.GetUtcNow());
        }
        catch (SQLiteException exception)
        {
            await RollBackGitAsync(operationId);
            _state = UnitOfWorkState.Disposed;
            throw StoreErrors.Translate(exception);
        }
        catch
        {
            await RollBackGitAsync(operationId);
            _state = UnitOfWorkState.Disposed;
            throw;
        }

        _state = UnitOfWorkState.Committed;
        AppMetrics.RecordCommit(operationId is not null);
        if (operationId is { } committed)
        {
            await FinishAsync(committed);
        }

        _events.PublishTo(clientEvents);
        await _events.DispatchAsync(dispatcher, cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        if (_state == UnitOfWorkState.Open)
        {
            await RollBackGitAsync(StartedOperation);
        }

        _state = UnitOfWorkState.Disposed;
        _changes.Clear();
        if (_connection is not null)
        {
            pool.Return(_connection);
            _connection = null;
        }
    }

    private async Task RollBackGitAsync(Guid? operationId)
    {
        if (operationId is not { } id)
        {
            return;
        }

        try
        {
            await executor.RollBackAsync(id, CancellationToken.None);
        }
        catch (Exception exception)
        {
            LogRollBackDeferred(id, exception);
            recovery.Request();
        }
        finally
        {
            active.Remove(id);
        }
    }

    private async Task FinishAsync(Guid operationId)
    {
        try
        {
            await executor.FinishAsync(operationId, CancellationToken.None);
        }
        catch (Exception exception)
        {
            LogFinishDeferred(operationId, exception);
            recovery.Request();
        }
        finally
        {
            active.Remove(operationId);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Operation {OperationId} could not be finished now; recovery will retry")]
    private partial void LogFinishDeferred(Guid operationId, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Operation {OperationId} could not be rolled back now; recovery will retry")]
    private partial void LogRollBackDeferred(Guid operationId, Exception exception);
}

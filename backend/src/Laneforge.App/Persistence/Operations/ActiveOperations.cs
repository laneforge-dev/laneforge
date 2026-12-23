using Laneforge.Common.Abstraction.Testing;

namespace Laneforge.App.Persistence.Operations;

[SingletonService]
internal sealed class ActiveOperations : IResettableState
{
    private readonly HashSet<Guid> _active = [];
    private readonly Lock _lock = new();

    public ValueTask ResetAsync(CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _active.Clear();
        }

        return ValueTask.CompletedTask;
    }

    public void Add(Guid operationId)
    {
        lock (_lock)
        {
            _active.Add(operationId);
        }
    }

    public void Remove(Guid operationId)
    {
        lock (_lock)
        {
            _active.Remove(operationId);
        }
    }

    public bool Contains(Guid operationId)
    {
        lock (_lock)
        {
            return _active.Contains(operationId);
        }
    }
}

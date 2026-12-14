namespace Laneforge.App.Persistence.Operations;

[SingletonService]
internal sealed class ActiveOperations
{
    private readonly HashSet<Guid> _active = [];
    private readonly Lock _lock = new();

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

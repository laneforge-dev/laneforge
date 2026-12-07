namespace Laneforge.Core.Store.Sqlite;

internal sealed class StoreChangeTracker
{
    private readonly List<Action> _pending = [];

    public void Enqueue(Action change) => _pending.Add(change);

    public IReadOnlyList<Action> Take()
    {
        Action[] changes = [.. _pending];
        _pending.Clear();
        return changes;
    }
}

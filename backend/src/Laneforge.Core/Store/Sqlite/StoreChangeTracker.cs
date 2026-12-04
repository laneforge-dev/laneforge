namespace Laneforge.Core.Store.Sqlite;

internal sealed class StoreChangeTracker
{
    private readonly AsyncLocal<List<Action>?> _pending = new();

    public void Enqueue(Action change) => (_pending.Value ??= []).Add(change);

    public IReadOnlyList<Action> Take()
    {
        if (_pending.Value is not { } pending)
        {
            return [];
        }

        Action[] changes = [.. pending];
        pending.Clear();
        _pending.Value = null;
        return changes;
    }
}

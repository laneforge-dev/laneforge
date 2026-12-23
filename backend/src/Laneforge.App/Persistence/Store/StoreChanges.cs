using System.Runtime.InteropServices;

namespace Laneforge.App.Persistence.Store;

internal sealed class StoreChanges(bool readOnly)
{
    private readonly List<StoreChange> _changes = [];

    public int Count => _changes.Count;

    public void Add(StoreChange change)
    {
        ThrowIfReadOnly();
        _changes.Add(change);
    }

    public void ThrowIfReadOnly()
    {
        if (readOnly)
        {
            throw new InvalidOperationException("Writes need an IUnitOfWork.");
        }
    }

    public void ApplyAll()
    {
        var span = CollectionsMarshal.AsSpan(_changes);
        for (var i = 0; i < span.Length; i++)
        {
            span[i].Table.Apply(span[i].Kind, span[i].Entity);
        }
    }

    public void Clear() => _changes.Clear();
}

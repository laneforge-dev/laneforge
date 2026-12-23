using System.Collections;

namespace Laneforge.SourceGenerators.Common.Models;

internal readonly struct EquatableArray<T>(ImmutableArray<T> items) : IEquatable<EquatableArray<T>>, IEnumerable<T>
    where T : IEquatable<T>
{
    private readonly ImmutableArray<T> _items = items;

    internal ImmutableArray<T> Items => _items.IsDefault ? ImmutableArray<T>.Empty : _items;

    internal bool IsEmpty => Items.IsEmpty;

    internal ImmutableArray<T> AddRange(ImmutableArray<T> items) => Items.AddRange(items);

    public bool Equals(EquatableArray<T> other) => Items.SequenceEqual(other.Items);

    public override bool Equals(object? obj) => obj is EquatableArray<T> other && Equals(other);

    public override int GetHashCode()
    {
        var hashCode = 17;

        foreach (var item in Items)
        {
            hashCode = hashCode * 31 + item.GetHashCode();
        }

        return hashCode;
    }

    public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)Items).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

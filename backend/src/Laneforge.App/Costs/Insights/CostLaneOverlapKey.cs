namespace Laneforge.App.Costs.Insights;

internal readonly struct CostLaneOverlapKey : IEquatable<CostLaneOverlapKey>
{
    private readonly string[] _laneKeys;

    public CostLaneOverlapKey(string[] laneKeys)
    {
        _laneKeys = laneKeys;
        Array.Sort(_laneKeys, StringComparer.Ordinal);
    }

    public IReadOnlyList<string> LaneKeys => _laneKeys;

    public bool Equals(CostLaneOverlapKey other) => _laneKeys.AsSpan().SequenceEqual(other._laneKeys);

    public override bool Equals(object? obj) => obj is CostLaneOverlapKey other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        for (var index = 0; index < _laneKeys.Length; index++)
        {
            hash.Add(_laneKeys[index], StringComparer.Ordinal);
        }

        return hash.ToHashCode();
    }

    public static bool operator ==(CostLaneOverlapKey left, CostLaneOverlapKey right) => left.Equals(right);

    public static bool operator !=(CostLaneOverlapKey left, CostLaneOverlapKey right) => !left.Equals(right);
}

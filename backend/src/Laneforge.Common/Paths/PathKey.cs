namespace Laneforge.Common.Paths;

public readonly struct PathKey(string path, IEqualityComparer<string> comparer) : IEquatable<PathKey>
{
    private readonly IEqualityComparer<string>? _comparer = comparer;

    public string Path { get; } = path;

    public static bool operator ==(PathKey left, PathKey right) => left.Equals(right);

    public static bool operator !=(PathKey left, PathKey right) => !left.Equals(right);

    public bool Equals(PathKey other) => (_comparer ?? StringComparer.Ordinal).Equals(Path, other.Path);

    public override bool Equals(object? obj) => obj is PathKey other && Equals(other);

    public override int GetHashCode() => Path is null ? 0 : (_comparer ?? StringComparer.Ordinal).GetHashCode(Path);

    public override string ToString() => Path;
}

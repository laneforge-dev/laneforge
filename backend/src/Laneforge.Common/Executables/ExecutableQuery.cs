namespace Laneforge.Common.Executables;

public sealed record ExecutableQuery(string Name)
{
    public string? ConfiguredPath { get; init; }
    public IReadOnlyList<string> KnownDirectories { get; init; } = [];
    public IReadOnlyList<string> KnownFiles { get; init; } = [];
}

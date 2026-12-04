namespace Laneforge.Core.Agents.Observed.Models;

internal sealed record ObservedLogLines(
    IReadOnlyList<string> Lines,
    long NextOffset,
    long Length,
    bool Restarted,
    bool HasMore,
    string BoundaryHash);

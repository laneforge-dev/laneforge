namespace Laneforge.Git.Models.History;

public sealed record GitLogRange(string BaseRevision, string HeadRevision, int Limit)
{
    public bool IncludeFiles { get; init; } = true;
}

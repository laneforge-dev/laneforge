namespace Laneforge.Git.Models.Changes;

public sealed record GitMergeRequest(string Revision, GitMergeMode Mode)
{
    public string? Message { get; init; }
}

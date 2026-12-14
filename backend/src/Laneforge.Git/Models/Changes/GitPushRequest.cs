namespace Laneforge.Git.Models.Changes;

public sealed record GitPushRequest(string Remote, IReadOnlyList<string> Branches)
{
    public bool SetUpstream { get; init; }
    public bool Atomic => Branches.Count > 1;
}

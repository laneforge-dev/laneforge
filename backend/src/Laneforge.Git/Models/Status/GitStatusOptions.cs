namespace Laneforge.Git.Models.Status;

public sealed record GitStatusOptions(string? BaseBranch)
{
    public bool IncludeCommitSubjects { get; init; } = true;
    public bool IncludeOrigin { get; init; } = true;
}

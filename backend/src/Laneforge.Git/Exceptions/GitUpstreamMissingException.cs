namespace Laneforge.Git.Exceptions;

public sealed class GitUpstreamMissingException(string branch)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "No upstream branch", GitErrorCodes.NoUpstream, $"Branch '{branch}' has no upstream branch.")
{
    public string Branch { get; } = branch;
}

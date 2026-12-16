namespace Laneforge.Git.Exceptions;

public sealed class GitUpstreamMissingException(string branch)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "No upstream branch", GitErrorCodes.NoUpstream, $"Branch '{branch}' has no upstream branch.")
{
    public string Branch { get; } = branch;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "branch", branch } };
}

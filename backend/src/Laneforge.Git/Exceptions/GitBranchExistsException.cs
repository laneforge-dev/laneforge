namespace Laneforge.Git.Exceptions;

public sealed class GitBranchExistsException(string branch)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Branch exists", GitErrorCodes.BranchExists, $"Branch '{branch}' already exists.")
{
    public string Branch { get; } = branch;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "branch", branch } };
}

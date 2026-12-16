namespace Laneforge.Git.Exceptions;

public sealed class BaseBranchNotFoundException(string? requestedBranch)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Base branch not found", GitErrorCodes.RepositoryBaseBranchNotFound, requestedBranch is null ? "No base branch could be found." : $"Base branch '{requestedBranch}' does not exist.")
{
    public string? RequestedBranch { get; } = requestedBranch;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "branch", requestedBranch } };
}

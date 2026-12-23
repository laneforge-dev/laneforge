namespace Laneforge.App.Workspaces.LaneGit.Exceptions;

public sealed class PullRequestConfirmationRequiredException(Guid laneId)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Confirmation required", ErrorCodes.PullRequestConfirmationRequired, "Confirm pushing the branch and creating the pull request.")
{
    public Guid LaneId { get; } = laneId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "laneId", laneId } };
}

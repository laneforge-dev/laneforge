namespace Laneforge.App.Workspaces.LaneGit.Exceptions;

public sealed class PullRequestConfirmationRequiredException(Guid laneId)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Confirmation required", ErrorCodes.PullRequestConfirmationRequired, "Confirm that the branch may be pushed and a GitHub pull request may be created.")
{
    public Guid LaneId { get; } = laneId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "laneId", laneId } };
}

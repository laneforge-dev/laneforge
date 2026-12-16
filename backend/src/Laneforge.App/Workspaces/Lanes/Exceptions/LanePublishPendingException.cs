namespace Laneforge.App.Workspaces.Lanes.Exceptions;

public sealed class LanePublishPendingException(Guid laneId)
    : LaneforgeException(LaneforgeErrorKind.Unavailable, "Lane not ready yet", ErrorCodes.OperationPending, $"Lane '{laneId}' was created and is being finished; it appears once its worktree is ready.")
{
    public Guid LaneId { get; } = laneId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "laneId", laneId } };
}

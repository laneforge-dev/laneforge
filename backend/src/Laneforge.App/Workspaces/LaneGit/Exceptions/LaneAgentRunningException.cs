namespace Laneforge.App.Workspaces.LaneGit.Exceptions;

public sealed class LaneAgentRunningException(Guid laneId)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Agent running", ErrorCodes.LaneGitAgentRunning, $"An agent is running in lane '{laneId}'. Stop it before changing the lane's git state.")
{
    public Guid LaneId { get; } = laneId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "laneId", laneId } };
}

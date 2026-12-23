namespace Laneforge.App.Tasks.Exceptions;

public sealed class TaskSessionUnknownException(string agentId, string externalSessionId)
    : LaneforgeException(LaneforgeErrorKind.NotFound, "Session unknown", ErrorCodes.TaskSessionUnknown, $"No Laneforge session matches {agentId} session '{externalSessionId}'.")
{
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "agentId", agentId }, { "externalSessionId", externalSessionId } };
}

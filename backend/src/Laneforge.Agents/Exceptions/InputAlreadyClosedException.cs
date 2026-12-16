namespace Laneforge.Agents.Exceptions;

public sealed class InputAlreadyClosedException(string requestId)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Input already closed", AgentsErrorCodes.InputClosed, $"Input request '{requestId}' is already closed.")
{
    public string RequestId { get; } = requestId;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "requestId", requestId } };
}

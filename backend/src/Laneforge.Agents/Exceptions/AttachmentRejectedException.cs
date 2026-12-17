namespace Laneforge.Agents.Exceptions;

public sealed class AttachmentRejectedException(string name, AttachmentRejection rejection, string explanation, long limit)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Attachment rejected", AgentsErrorCodes.AttachmentRejected, $"Attachment '{name}' was rejected: {explanation}")
{
    public string Name { get; } = name;
    public AttachmentRejection Rejection { get; } = rejection;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "name", name }, { ErrorValues.Reason, rejection.ToText() }, { "limit", limit } };
}

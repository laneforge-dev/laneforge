namespace Laneforge.Agents.Common.Sessions;

internal static class UserDenial
{
    public static string? Reason(PendingInputAnswer answer) =>
        answer.Decision == PendingInputDecision.Deny && answer.Message?.Trim() is { Length: > 0 } reason ? reason : null;

    public static string Frame(PendingInputKind kind, string reason) => kind switch
    {
        PendingInputKind.Plan => $"The user wants you to keep planning: {reason}",
        PendingInputKind.Question => $"The user declined to answer: {reason}",
        _ => $"The user denied this request: {reason}"
    };
}

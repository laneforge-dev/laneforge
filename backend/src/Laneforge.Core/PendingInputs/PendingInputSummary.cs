namespace Laneforge.Core.PendingInputs;

internal static class PendingInputSummary
{
    public static string Describe(PendingInputRequest request, PendingInputAnswer answer)
    {
        var subject = request.Detail is { Length: > 0 } detail && request.Kind == PendingInputKind.Approval
            ? $"{request.Title}: {FirstLine(detail)}"
            : request.Title;

        return (request.Kind, answer.Decision) switch
        {
            (PendingInputKind.Question, PendingInputDecision.Deny) => $"Declined to answer: {subject}",
            (PendingInputKind.Question, _) => $"Answered: {string.Join("; ", answer.Answers.Select(pair => $"{pair.Key} → {pair.Value}"))}",
            (PendingInputKind.Plan, PendingInputDecision.Deny) => WithMessage("Kept planning", answer.Message),
            (PendingInputKind.Plan, _) => $"Approved the plan ({answer.PlanMode ?? AgentModes.AcceptEdits})",
            (_, PendingInputDecision.Deny) => WithMessage($"Denied {subject}", answer.Message),
            (_, PendingInputDecision.AllowForSession) => $"Allowed for this session: {subject}",
            _ => $"Allowed {subject}"
        };
    }

    private static string WithMessage(string text, string? message) =>
        message is { Length: > 0 } ? $"{text}: {message}" : text;

    private static string FirstLine(string text)
    {
        var line = text.Split('\n', 2)[0];
        return line.Length > 120 ? $"{line[..120]}…" : line;
    }
}

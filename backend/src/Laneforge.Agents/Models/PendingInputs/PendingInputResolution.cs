namespace Laneforge.Agents.Models.PendingInputs;

public sealed record PendingInputResolution(
    PendingInputKind Kind,
    PendingInputAction Action,
    string? ToolName,
    string? Subject,
    PendingInputAnswer? Answer)
{
    public static PendingInputResolution Of(PendingInputRequest request, PendingInputAnswer? answer) =>
        new(request.Kind, request.Action, request.ToolName, request.Subject, answer);
}

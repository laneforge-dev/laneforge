namespace Laneforge.Core.PendingInputs.Models;

internal sealed record PendingInputAnswer(
    PendingInputDecision Decision,
    string? Message = null,
    string? PlanMode = null)
{
    public IReadOnlyDictionary<string, string> Answers { get; init; } = new Dictionary<string, string>();
}

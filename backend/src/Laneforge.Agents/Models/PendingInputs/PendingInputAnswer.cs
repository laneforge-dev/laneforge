namespace Laneforge.Agents.Models.PendingInputs;

public sealed record PendingInputAnswer(PendingInputDecision Decision, string? Message, string? PlanMode, IReadOnlyDictionary<string, string> Answers);

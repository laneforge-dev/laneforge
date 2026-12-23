using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.Contracts.Sessions.Requests;

public sealed record AnswerPendingInputRequest(
    PendingInputDecisionContract Decision,
    string? Message,
    IReadOnlyDictionary<string, string>? Answers,
    string? PlanMode);

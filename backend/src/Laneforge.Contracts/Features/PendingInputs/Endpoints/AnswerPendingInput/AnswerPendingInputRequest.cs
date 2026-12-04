using Laneforge.Contracts.Features.PendingInputs.Models;

namespace Laneforge.Contracts.Features.PendingInputs.Endpoints.AnswerPendingInput;

public sealed record AnswerPendingInputRequest(
    PendingInputDecisionContract Decision,
    string? Message,
    IReadOnlyDictionary<string, string>? Answers,
    string? PlanMode);

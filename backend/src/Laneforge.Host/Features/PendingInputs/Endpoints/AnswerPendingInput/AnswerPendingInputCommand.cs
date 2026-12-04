using Laneforge.Contracts.Features.PendingInputs.Models;

namespace Laneforge.Host.Features.PendingInputs.Endpoints.AnswerPendingInput;

internal sealed record AnswerPendingInputCommand(
    Guid PendingInputId,
    PendingInputDecisionContract Decision,
    string? Message,
    IReadOnlyDictionary<string, string> Answers,
    string? PlanMode) : ICommand<PendingInputContract>;

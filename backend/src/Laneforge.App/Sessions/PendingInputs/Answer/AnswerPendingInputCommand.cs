using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.PendingInputs.Answer;

public sealed record AnswerPendingInputCommand(
    Guid PendingInputId,
    PendingInputDecisionContract Decision,
    string? Message,
    IReadOnlyDictionary<string, string> Answers,
    string? PlanMode) : ICommand<PendingInputContract>;

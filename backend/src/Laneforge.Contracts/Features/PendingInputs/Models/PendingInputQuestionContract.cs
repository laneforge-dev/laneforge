namespace Laneforge.Contracts.Features.PendingInputs.Models;

public sealed record PendingInputQuestionContract(
    string Question,
    string? Header,
    bool MultiSelect,
    IReadOnlyList<PendingInputOptionContract> Options);

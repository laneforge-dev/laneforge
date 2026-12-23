namespace Laneforge.Contracts.Sessions.Models;

public sealed record PendingInputQuestionContract(
    string Question,
    string? Header,
    bool MultiSelect,
    IReadOnlyList<PendingInputOptionContract> Options);

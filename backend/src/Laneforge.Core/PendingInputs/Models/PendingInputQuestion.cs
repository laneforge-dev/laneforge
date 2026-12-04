namespace Laneforge.Core.PendingInputs.Models;

internal sealed record PendingInputQuestion(
    string Question,
    string? Header,
    bool MultiSelect,
    IReadOnlyList<PendingInputOption> Options);

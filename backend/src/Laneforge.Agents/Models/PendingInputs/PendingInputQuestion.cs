namespace Laneforge.Agents.Models.PendingInputs;

public sealed record PendingInputQuestion(string Question, string? Header, bool MultiSelect, IReadOnlyList<PendingInputOption> Options);

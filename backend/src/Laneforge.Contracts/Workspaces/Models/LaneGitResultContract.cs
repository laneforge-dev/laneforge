namespace Laneforge.Contracts.Workspaces.Models;

public sealed record LaneGitResultContract(
    LaneGitOutcomeContract Outcome,
    string Output,
    IReadOnlyList<string> ConflictedFiles,
    string? ResolvePrompt);

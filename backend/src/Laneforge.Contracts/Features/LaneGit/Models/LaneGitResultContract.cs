namespace Laneforge.Contracts.Features.LaneGit.Models;

public sealed record LaneGitResultContract(
    LaneGitOutcomeContract Outcome,
    string Output,
    IReadOnlyList<string> ConflictedFiles,
    bool ConflictsKept);

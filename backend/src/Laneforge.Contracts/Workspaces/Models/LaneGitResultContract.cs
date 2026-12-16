using Laneforge.Contracts.Common;

namespace Laneforge.Contracts.Workspaces.Models;

public sealed record LaneGitResultContract(
    LaneGitOutcomeContract Outcome,
    DisplayTextContract Output,
    IReadOnlyList<string> ConflictedFiles,
    string? ResolvePrompt);

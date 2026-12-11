namespace Laneforge.Contracts.Features.LaneDeletions.Models;

public sealed record LaneDeletionResultContract(int DeletedRuns, int PendingRuns, bool WorktreeRemoved);

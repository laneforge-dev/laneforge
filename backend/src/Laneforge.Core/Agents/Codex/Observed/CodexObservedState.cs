using Laneforge.Core.Agents.Codex.Protocol.Rollout;
using Laneforge.Core.Agents.Media;
using Laneforge.Core.Agents.Observed.Models;

namespace Laneforge.Core.Agents.Observed;

internal sealed class CodexObservedState
{
    public string? SessionId { get; set; }

    public bool IsGuardianReview { get; set; }

    public string? Cwd { get; set; }

    public string? Model { get; set; }

    public string? Branch { get; set; }

    public RolloutTokenUsage? PreviousTotal { get; set; }

    public bool TurnCompleted { get; set; }

    public ObservedTurnPhase? TurnPhase { get; set; }

    public List<AgentEvent> Events { get; } = [];

    public AgentMediaScanner Media { get; } = new();

    public HashSet<string> ImageGenerationIds { get; } = new(StringComparer.Ordinal);
}

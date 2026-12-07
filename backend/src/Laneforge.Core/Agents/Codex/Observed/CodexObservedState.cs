using Laneforge.Core.Agents.Codex.Protocol.Rollout;

namespace Laneforge.Core.Agents.Observed;

internal sealed class CodexObservedState
{
    public string? SessionId { get; set; }

    public bool IsGuardianReview { get; set; }

    public string? Cwd { get; set; }

    public string? Model { get; set; }

    public RolloutTokenUsage? PreviousTotal { get; set; }

    public bool TurnCompleted { get; set; }

    public List<AgentEvent> Events { get; } = [];
}

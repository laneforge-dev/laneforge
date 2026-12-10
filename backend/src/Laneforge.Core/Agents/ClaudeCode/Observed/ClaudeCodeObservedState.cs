using Laneforge.Core.Agents.ClaudeCode;
using Laneforge.Core.Agents.Observed.Models;

namespace Laneforge.Core.Agents.Observed;

internal sealed class ClaudeCodeObservedState
{
    public string? SessionId { get; set; }

    public string? Cwd { get; set; }

    public string? CustomTitle { get; set; }

    public string? AgentName { get; set; }

    public double? TotalCost { get; set; }

    public string? Branch { get; set; }

    public string? LastUsageMessageId { get; set; }

    public int LastUsageIndex { get; set; } = -1;

    public bool TurnCompleted { get; set; }

    public ObservedTurnPhase? TurnPhase { get; set; }

    public List<AgentEvent> Events { get; } = [];

    public ClaudeCodeMedia Media { get; } = new();
}

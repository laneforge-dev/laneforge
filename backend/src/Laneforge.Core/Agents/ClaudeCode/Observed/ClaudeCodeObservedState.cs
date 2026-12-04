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

    public List<AgentEvent> Events { get; } = [];
}

using System.Text.Json.Serialization;
using Laneforge.Agents.Abstraction.Observed;
using Laneforge.Agents.Claude.Parsing;

namespace Laneforge.Agents.Claude.Observed;

internal sealed class ClaudeObservedState : IObservedState
{
    public string? SessionId { get; set; }

    public string? Cwd { get; set; }

    public string? CustomTitle { get; set; }

    public string? AgentName { get; set; }

    public string? Branch { get; set; }

    public string? Model { get; set; }

    public double? TotalCost { get; set; }

    public string? LastUsageMessageId { get; set; }

    public long LastUsageInputTokens { get; set; }

    public long LastUsageCachedInputTokens { get; set; }

    public long LastUsageCacheWriteTokens { get; set; }

    public long LastUsageOutputTokens { get; set; }

    public ObservedTurn Turn { get; set; }

    [JsonIgnore]
    public int LastUsageIndex { get; set; } = -1;

    [JsonIgnore]
    public ClaudeMedia Media { get; } = new(null);

    [JsonIgnore]
    public string? Title => CustomTitle ?? AgentName;

    public void Reset()
    {
        SessionId = null;
        Cwd = null;
        CustomTitle = null;
        AgentName = null;
        Branch = null;
        Model = null;
        TotalCost = null;
        LastUsageMessageId = null;
        LastUsageInputTokens = 0;
        LastUsageCachedInputTokens = 0;
        LastUsageCacheWriteTokens = 0;
        LastUsageOutputTokens = 0;
        Turn = ObservedTurn.Open;
        LastUsageIndex = -1;
    }
}

using Laneforge.Agents.Models.Identity;

namespace Laneforge.App.Settings;

internal sealed record AgentsSettings(IReadOnlyDictionary<string, AgentSettings> Agents)
{
    public static AgentsSettings Default { get; } = new(new Dictionary<string, AgentSettings>(StringComparer.Ordinal));

    public AgentSettings For(AgentId agentId) => Agents.TryGetValue(agentId.Value, out var settings) ? settings : AgentSettings.Default;
}

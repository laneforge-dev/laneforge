using Laneforge.Agents.Models.Identity;

namespace Laneforge.App.Settings.Models;

internal sealed record AgentsSettings
{
    public IReadOnlyDictionary<string, AgentEntrySettings> Agents { get; init; } = new Dictionary<string, AgentEntrySettings>(StringComparer.Ordinal);

    public AgentSettings For(AgentId agentId) =>
        Agents.TryGetValue(agentId.Value, out var entry)
            ? new AgentSettings(entry.ExecutablePath) { HomePath = entry.HomePath }
            : AgentSettings.Default;

    public AgentsSettings WithModelDefault(AgentId agentId, string? model, string? effort)
    {
        var current = Agents.GetValueOrDefault(agentId.Value);
        if (current?.DefaultModel == model && current?.DefaultEffort == effort)
        {
            return this;
        }

        var agents = new Dictionary<string, AgentEntrySettings>(Agents, StringComparer.Ordinal)
        {
            [agentId.Value] = (current ?? new AgentEntrySettings()) with { DefaultModel = model, DefaultEffort = effort }
        };
        return this with { Agents = agents };
    }

    public AgentsSettings WithExecutablePath(AgentId agentId, string? executablePath)
    {
        var current = Agents.GetValueOrDefault(agentId.Value);
        if (current?.ExecutablePath == executablePath && (current is not null || executablePath is null))
        {
            return this;
        }

        var agents = new Dictionary<string, AgentEntrySettings>(Agents, StringComparer.Ordinal)
        {
            [agentId.Value] = (current ?? new AgentEntrySettings()) with { ExecutablePath = executablePath }
        };
        return this with { Agents = agents };
    }
}

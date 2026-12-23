using Laneforge.Agents.Models.Identity;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Settings;

namespace Laneforge.App.Settings;

[SingletonService]
internal sealed class LastUsedAgent(ISettings<LastUsedAgentSettings> lastUsed)
{
    public LastUsedAgentSettings Current => lastUsed.Current;

    public async Task RecordAsync(AgentId agent, string? model, string? effort, CancellationToken cancellationToken)
    {
        var next = new LastUsedAgentSettings { AgentId = agent.Value, Model = model, Effort = effort };
        if (next != lastUsed.Current)
        {
            await lastUsed.SaveAsync(next, cancellationToken);
        }
    }
}

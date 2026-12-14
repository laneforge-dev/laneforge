using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Identity;

namespace Laneforge.Cli.Commands.Hooks;

[RegisterCommands]
internal sealed class HooksCommand(IAgentFactory agents)
{
    [Command("hooks install")]
    public Task InstallAsync([Argument] string agentId, string? executable = null, CancellationToken cancellationToken = default) =>
        agents.Get(new AgentId(agentId)).Hooks.InstallAsync(new AgentSettings(executable), cancellationToken);

    [Command("hooks remove")]
    public Task RemoveAsync([Argument] string agentId, string? executable = null, CancellationToken cancellationToken = default) =>
        agents.Get(new AgentId(agentId)).Hooks.RemoveAsync(new AgentSettings(executable), cancellationToken);
}

using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Abstraction.Parts;
using Laneforge.Agents.Models.Identity;

namespace Laneforge.Cli.Commands.Hooks;

[RegisterCommands]
internal sealed class HooksCommand(IAgentFactory agents)
{
    /// <summary>Install the Laneforge plugin with its hooks and the share_file tool for an agent</summary>
    /// <param name="agentId">Agent id, for example claude-code or codex</param>
    /// <param name="executable">Path of the agent executable</param>
    /// <param name="cancellationToken">Cancels the installation</param>
    [Command("hooks install")]
    public Task InstallAsync([Argument] string agentId, [HideDefaultValue] string? executable = null, CancellationToken cancellationToken = default) =>
        Hooks(agentId).InstallAsync(new AgentSettings(executable), cancellationToken);

    /// <summary>Trust the installed Laneforge hooks where the agent asks for it</summary>
    /// <param name="agentId">Agent id, for example codex</param>
    /// <param name="executable">Path of the agent executable</param>
    /// <param name="cancellationToken">Cancels the request</param>
    [Command("hooks trust")]
    public Task TrustAsync([Argument] string agentId, [HideDefaultValue] string? executable = null, CancellationToken cancellationToken = default) =>
        Hooks(agentId).TrustAsync(new AgentSettings(executable), cancellationToken);

    /// <summary>Remove the Laneforge plugin, its hooks and their trust entries from an agent</summary>
    /// <param name="agentId">Agent id, for example claude-code or codex</param>
    /// <param name="executable">Path of the agent executable</param>
    /// <param name="cancellationToken">Cancels the removal</param>
    [Command("hooks remove")]
    public Task RemoveAsync([Argument] string agentId, [HideDefaultValue] string? executable = null, CancellationToken cancellationToken = default) =>
        Hooks(agentId).RemoveAsync(new AgentSettings(executable), cancellationToken);

    private IAgentHooks Hooks(string agentId) => agents.Get(new AgentId(agentId)).Hooks;
}

using Laneforge.Agents.Texts;

namespace Laneforge.Agents.Common.Hooks;

internal static class AgentHookMessages
{
    private const string Agent = "agent";

    public static DisplayText CliMissing(AgentDescriptor agent) =>
        new(
            AgentsTextCodes.HooksCliMissing,
            $"The {agent.ExecutableName} command was not found.",
            new ErrorValues { { Agent, agent.DisplayName }, { "command", agent.ExecutableName } });

    public static DisplayText PluginsUnreadable(AgentDescriptor agent) =>
        new(AgentsTextCodes.HooksPluginsUnreadable, $"Laneforge could not read the {agent.DisplayName} plugins.", new ErrorValues { { Agent, agent.DisplayName } });

    public static DisplayText TrustUnreadable(AgentDescriptor agent) =>
        new(AgentsTextCodes.HooksTrustUnreadable, $"Laneforge could not read the {agent.DisplayName} hook trust state.", new ErrorValues { { Agent, agent.DisplayName } });

    public static DisplayText VersionMismatch(string installed, string expected) =>
        new(AgentsTextCodes.HooksVersionMismatch, $"Installed {installed}, expected {expected}.", new ErrorValues { { "installed", installed }, { "expected", expected } });
}

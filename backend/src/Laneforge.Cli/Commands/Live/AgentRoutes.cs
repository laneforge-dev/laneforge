using Laneforge.Agents.Models.Hooks;
using Laneforge.Agents.Models.Identity;
using Laneforge.Contracts.Common;

namespace Laneforge.Cli.Commands.Live;

internal static class AgentRoutes
{
    public static string Hook(AgentId agentId, AgentHookKind hookKind) => $"{ApiRoutes.Hooks.Root}/{agentId.Value}/{hookKind.ToText()}";

    public static string Launcher(AgentId agentId) => $"{ApiRoutes.Hooks.Root}/{agentId.Value}/launcher";
}

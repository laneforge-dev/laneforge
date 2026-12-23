namespace Laneforge.Server.Endpoints;

internal static class AgentRoute
{
    public static string Typed(string template) => template.Replace("{agentId}", "{agentId:guid}", StringComparison.Ordinal);
}

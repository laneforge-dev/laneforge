using System.Text;

namespace Laneforge.Cli.Live;

internal static class AgentTaskRoutes
{
    public const string Current = "/api/agent/task";
    public const string CheckItem = "/api/agent/task/check-item";
    public const string Attachments = "/api/agent/task/attachments";
    public const string Collection = "/api/agent/tasks";

    public static string For(string route, AgentTaskCaller caller)
    {
        var path = new StringBuilder(route).Append("?agentId=").Append(Uri.EscapeDataString(caller.Agent));
        if (caller.SessionId is { Length: > 0 } session)
        {
            path.Append("&sessionId=").Append(Uri.EscapeDataString(session));
        }

        if (caller.Cwd is { Length: > 0 } cwd)
        {
            path.Append("&cwd=").Append(Uri.EscapeDataString(cwd));
        }

        return path.ToString();
    }
}

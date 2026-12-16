using System.Globalization;

namespace Laneforge.Agents.Common.Sessions;

internal static class SessionEnd
{
    public static void From(AgentExit exit, bool stopRequested, string? externalSessionId, AgentDescriptor descriptor, List<AgentEvent> events)
    {
        if (stopRequested || exit.IsClean)
        {
            events.Add(new StatusChanged(AgentStatus.Stopped, externalSessionId, null));
            return;
        }

        var detail = string.IsNullOrWhiteSpace(exit.ErrorTail) ? null : exit.ErrorTail.Trim();
        events.Add(exit.ConnectionLost
            ? new ErrorRaised(AgentsErrorCodes.ConnectionClosed, detail, new ErrorValues { { "agentId", descriptor.Id.Value } })
            : new ErrorRaised(AgentsErrorCodes.ProcessExited, detail, new ErrorValues { { "agentId", descriptor.Id.Value }, { "exitCode", exit.ExitCode?.ToString(CultureInfo.InvariantCulture) } }));
        events.Add(new StatusChanged(AgentStatus.Failed, externalSessionId, null));
    }
}

using System.Globalization;

namespace Laneforge.Agents.Common.Sessions;

internal static class SessionEnd
{
    public static void From(AgentExit exit, bool stopRequested, string? externalSessionId, AgentDescriptor descriptor, bool resumeFailed, List<AgentEvent> events)
    {
        if (stopRequested || exit.IsClean)
        {
            events.Add(new StatusChanged(AgentStatus.Stopped, externalSessionId, null));
            return;
        }

        var detail = string.IsNullOrWhiteSpace(exit.ErrorTail) ? null : exit.ErrorTail.Trim();
        events.Add(resumeFailed ? new ErrorRaised(AgentsErrorCodes.ResumeFailed, detail) : ExitError(exit, descriptor, detail));
        events.Add(new StatusChanged(AgentStatus.Failed, externalSessionId, null));
    }

    private static ErrorRaised ExitError(AgentExit exit, AgentDescriptor descriptor, string? detail) => exit.ConnectionLost
        ? new ErrorRaised(AgentsErrorCodes.ConnectionClosed, detail, new ErrorValues { { "agentId", descriptor.Id.Value } })
        : new ErrorRaised(AgentsErrorCodes.ProcessExited, detail, new ErrorValues { { "agentId", descriptor.Id.Value }, { "exitCode", exit.ExitCode?.ToString(CultureInfo.InvariantCulture) } });
}

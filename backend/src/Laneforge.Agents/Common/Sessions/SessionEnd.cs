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

        var reason = exit.ConnectionLost
            ? $"The connection to {descriptor.DisplayName} closed. {exit.ErrorTail}"
            : $"{descriptor.DisplayName} exited with code {exit.ExitCode}. {exit.ErrorTail}";
        events.Add(new ErrorRaised(reason.Trim()));
        events.Add(new StatusChanged(AgentStatus.Failed, externalSessionId, null));
    }
}

using System.Text.Json;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.Events.Services;
using Laneforge.Host.Features.LiveSessions.Services;

namespace Laneforge.Host.Features.Agents.Services;

[SingletonService]
internal sealed class AgentEventPublisher(ServerEventBroadcaster broadcaster, LiveSessionRegistry liveSessions)
{
    public void PublishEvent(AgentEventRecord record) =>
        broadcaster.Publish(
            ServerEventTypes.AgentEvent,
            JsonSerializer.Serialize(record.ToContract(), LaneforgeJsonContext.Default.AgentEventContract));

    public void PublishSession(AgentSession session, bool isLive) =>
        broadcaster.Publish(
            ServerEventTypes.AgentUpdated,
            JsonSerializer.Serialize(session.ToContract(isLive, liveSessions), LaneforgeJsonContext.Default.AgentSessionContract));
}

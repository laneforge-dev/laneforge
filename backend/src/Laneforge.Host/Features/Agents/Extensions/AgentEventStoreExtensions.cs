using System.Text.Json;
using Laneforge.Core.Agents.Json;

namespace Laneforge.Host.Features.Agents.Extensions;

internal static class AgentEventStoreExtensions
{
    internal static AgentEventWrite ToWrite(this AgentEvent agentEvent) =>
        new(
            AgentEventKindText.ToText(agentEvent.Kind),
            JsonSerializer.Serialize(agentEvent, AgentEventJsonContext.Default.AgentEvent));

    extension(IStoreSet<AgentEventRecord> events)
    {
        internal AgentEventRecord Add(Guid sessionId, AgentEventWrite write, DateTimeOffset createdAt)
        {
            var record = new AgentEventRecord(0, sessionId, 0, write.Kind, write.Payload, createdAt);
            events.Add(record);
            return record;
        }

        internal AgentEventRecord Add(Guid sessionId, AgentEvent agentEvent, DateTimeOffset createdAt) =>
            events.Add(sessionId, agentEvent.ToWrite(), createdAt);
    }
}

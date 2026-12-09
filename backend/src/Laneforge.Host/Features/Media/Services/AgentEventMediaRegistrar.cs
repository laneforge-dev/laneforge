using Laneforge.Core.Media;
using Laneforge.Core.Media.Models;

namespace Laneforge.Host.Features.Media.Services;

[ScopedService]
internal sealed class AgentEventMediaRegistrar(SessionMediaRegistry registry)
{
    public async Task<IReadOnlyList<IReadOnlyList<PreparedMediaCapture>>> PrepareAsync(
        IReadOnlyList<AgentEvent> events,
        CancellationToken cancellationToken)
    {
        List<IReadOnlyList<PreparedMediaCapture>> prepared = new(events.Count);
        foreach (var agentEvent in events)
        {
            prepared.Add(await registry.PrepareAsync(agentEvent.MediaCaptures, cancellationToken));
        }

        return prepared;
    }

    public async Task<IReadOnlyList<AgentEvent>> AttachAsync(
        Guid sessionId,
        IReadOnlyList<AgentEvent> events,
        IReadOnlyList<IReadOnlyList<PreparedMediaCapture>> prepared,
        CancellationToken cancellationToken)
    {
        if (prepared.All(captures => captures.Count == 0))
        {
            return [.. events.Select(agentEvent => agentEvent.MediaCaptures is null ? agentEvent : agentEvent with { MediaCaptures = null })];
        }

        var batch = await registry.BeginAsync(sessionId, cancellationToken);
        List<AgentEvent> attached = new(events.Count);
        for (var index = 0; index < events.Count; index++)
        {
            var agentEvent = events[index] with { MediaCaptures = null };
            var references = prepared[index].Count == 0
                ? []
                : batch.Register(batch.NextEventSequence + index, prepared[index]);
            attached.Add(references.Count == 0 ? agentEvent : agentEvent with { Media = [.. agentEvent.Media ?? [], .. references] });
        }

        batch.Complete();
        return attached;
    }
}

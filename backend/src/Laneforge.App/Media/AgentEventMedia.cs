using Laneforge.Agents.Models.Events;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Sessions.Models;

namespace Laneforge.App.Media;

[ScopedService]
internal sealed class AgentEventMedia(SessionMediaRegistry registry)
{
    public async Task<PreparedEventMedia> PrepareAsync(IReadOnlyList<AgentEvent> events, CancellationToken cancellationToken)
    {
        var perEvent = new IReadOnlyList<PreparedMediaCapture>[events.Count];
        var empty = true;
        for (var index = 0; index < events.Count; index++)
        {
            var captures = events[index] switch
            {
                TextReceived text => text.Media,
                ToolFinished finished => finished.Media,
                _ => []
            };
            perEvent[index] = captures.Count == 0 ? [] : await registry.PrepareAsync(captures, cancellationToken);
            empty &= perEvent[index].Count == 0;
        }

        return new PreparedEventMedia(perEvent) { IsEmpty = empty };
    }

    public async Task<SessionMediaBatch?> BeginAsync(IUnitOfWork work, AgentSessionRecord session, PreparedEventMedia prepared, CancellationToken cancellationToken) =>
        prepared.IsEmpty ? null : await registry.BeginAsync(work, session, cancellationToken);
}

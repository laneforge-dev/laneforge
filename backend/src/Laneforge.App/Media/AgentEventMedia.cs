using Laneforge.Agents.Models.Events;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Sessions.Models;

namespace Laneforge.App.Media;

[ScopedService]
internal sealed class AgentEventMedia
{
    public Task<PreparedEventMedia> PrepareAsync(IReadOnlyList<AgentEvent> events, CancellationToken cancellationToken)
    {
        var perEvent = new IReadOnlyList<AgentMediaCapture>[events.Count];
        for (var index = 0; index < events.Count; index++)
        {
            perEvent[index] = events[index] switch
            {
                TextReceived text => text.Media,
                ToolFinished finished => finished.Media,
                _ => []
            };
        }

        return Task.FromResult(new PreparedEventMedia(perEvent));
    }

    public Task<SessionMediaBatch?> BeginAsync(IUnitOfWork work, AgentSessionRecord session, PreparedEventMedia prepared, CancellationToken cancellationToken) =>
        Task.FromResult<SessionMediaBatch?>(null);
}

using Laneforge.Host.Features.Agents.Extensions;

namespace Laneforge.Host.Features.Agents.Services;

[ScopedService]
internal sealed class AgentResponseTracker(ILaneforgeDatabase database, AgentSessionWriter writer)
{
    private static readonly string TextKind = AgentEventKindText.ToText(AgentEventKind.Text);
    private static readonly string PromptKind = AgentEventKindText.ToText(AgentEventKind.Prompt);

    public async Task<AgentSession?> RecordCompletedTurnAsync(Guid sessionId, bool read, CancellationToken cancellationToken)
    {
        var response = await database.AgentEvents.LatestOfKind(sessionId, TextKind).FirstOrDefaultAsync(cancellationToken);
        if (response is null)
        {
            return null;
        }

        var prompt = await database.AgentEvents.LatestOfKind(sessionId, PromptKind).FirstOrDefaultAsync(cancellationToken);
        if (prompt is not null && prompt.Sequence > response.Sequence)
        {
            return null;
        }

        return await writer.UpdateAsync(sessionId, session => session.WithResponse(response.Sequence, read), cancellationToken);
    }

    public Task<AgentSession?> MarkReadAsync(Guid sessionId, CancellationToken cancellationToken) =>
        writer.UpdateAsync(sessionId, session => session.MarkResponseRead(), cancellationToken);

    public Task<AgentSession?> MarkReadAsync(Guid sessionId, long? upTo, CancellationToken cancellationToken) =>
        writer.UpdateAsync(sessionId, session => session.MarkResponseRead(upTo), cancellationToken);
}

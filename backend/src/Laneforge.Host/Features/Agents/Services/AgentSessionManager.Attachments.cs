namespace Laneforge.Host.Features.Agents.Services;

internal sealed partial class AgentSessionManager
{
    public async Task SweepAttachmentsAsync(CancellationToken cancellationToken)
    {
        var sessions = await database.AgentSessions.NewestFirst().ToListAsync(cancellationToken);
        attachments.Sweep(sessions.Select(session => session.Id).ToHashSet());
    }
}

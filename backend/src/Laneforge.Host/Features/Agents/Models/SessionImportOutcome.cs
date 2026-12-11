namespace Laneforge.Host.Features.Agents.Models;

internal sealed record SessionImportOutcome(Guid? SessionId, SessionImportSkipReason? Skipped)
{
    public static SessionImportOutcome Imported(Guid sessionId) => new(sessionId, null);

    public static SessionImportOutcome Skip(SessionImportSkipReason reason) => new(null, reason);
}

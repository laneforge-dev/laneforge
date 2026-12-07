using SQLite.Framework;
using SQLite.Framework.Extensions;

namespace Laneforge.Core.Store.Sqlite.Sets;

internal sealed class AgentSessionSet(SQLiteTable<AgentSession> table, StoreChangeTracker changes)
    : StoreSet<AgentSession>(table, changes), IAgentSessionSet
{
    private readonly StoreChangeTracker _changes = changes;

    public void SetArchivedAt(Guid sessionId, DateTimeOffset? archivedAt)
    {
        var stored = archivedAt?.ToUniversalTime();
        _changes.Enqueue(() => Table
            .Where(session => session.Id == sessionId)
            .ExecuteUpdate(setters => setters
                .Set(session => session.ArchivedAt, stored)
                .Set(session => session.Revision, session => session.Revision + 1)));
    }

    public void IncrementRevision(Guid sessionId) =>
        _changes.Enqueue(() => Table
            .Where(session => session.Id == sessionId)
            .ExecuteUpdate(setters => setters.Set(session => session.Revision, session => session.Revision + 1)));

    public void SetLastVerification(Guid sessionId, string command, bool passed, DateTimeOffset finishedAt)
    {
        bool? storedPassed = passed;
        DateTimeOffset? storedAt = finishedAt.ToUniversalTime();
        _changes.Enqueue(() => Table
            .Where(session => session.Id == sessionId)
            .ExecuteUpdate(setters => setters
                .Set(session => session.LastVerificationCommand, command)
                .Set(session => session.LastVerificationPassed, storedPassed)
                .Set(session => session.LastVerificationAt, storedAt)));
    }

    protected override void Write(AgentSession session)
    {
        var id = session.Id;
        Table
            .Where(stored => stored.Id == id)
            .ExecuteUpdate(setters => setters
                .Set(stored => stored.Kind, session.Kind)
                .Set(stored => stored.Vendor, session.Vendor)
                .Set(stored => stored.RepositoryId, session.RepositoryId)
                .Set(stored => stored.LaneId, session.LaneId)
                .Set(stored => stored.ExternalSessionId, session.ExternalSessionId)
                .Set(stored => stored.Cwd, session.Cwd)
                .Set(stored => stored.Mode, session.Mode)
                .Set(stored => stored.Status, session.Status)
                .Set(stored => stored.Title, session.Title)
                .Set(stored => stored.TotalCostUsd, session.TotalCostUsd)
                .Set(stored => stored.CostEstimated, session.CostEstimated)
                .Set(stored => stored.ConciseResponses, session.ConciseResponses)
                .Set(stored => stored.CompactCommandOutput, session.CompactCommandOutput)
                .Set(stored => stored.UpdatedAt, session.UpdatedAt)
                .Set(stored => stored.Revision, session.Revision));
    }
}

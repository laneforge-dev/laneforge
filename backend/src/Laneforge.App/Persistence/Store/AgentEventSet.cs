using Laneforge.App.Persistence.Connections;
using Laneforge.App.Sessions.Models;
using SQLite.Framework;

namespace Laneforge.App.Persistence.Store;

internal sealed class AgentEventSet(LaneforgeConnection connection, SQLiteTable<AgentEventRecord> table, StoreChanges changes)
    : StoreSet<AgentEventRecord>(table, changes)
{
    protected override void Insert(AgentEventRecord agentEvent)
    {
        var inserted = connection.Query<AgentEventInsertResult>(
            """
            INSERT INTO agent_events (session_id, sequence, kind, payload, created_at)
            VALUES (@session_id, @sequence, @kind, @payload, @created_at)
            RETURNING id AS Id;
            """,
            new SQLiteParameter { Name = "@session_id", Value = SqliteValues.FromGuid(agentEvent.SessionId) },
            new SQLiteParameter { Name = "@sequence", Value = agentEvent.Sequence },
            new SQLiteParameter { Name = "@kind", Value = agentEvent.Kind },
            new SQLiteParameter { Name = "@payload", Value = agentEvent.Payload },
            new SQLiteParameter { Name = "@created_at", Value = SqliteValues.FromTimestamp(agentEvent.CreatedAt) });
        var row = inserted.SingleOrDefault()
                  ?? throw new InvalidOperationException($"Event for session '{agentEvent.SessionId}' was not inserted.");
        agentEvent.Id = row.Id;
    }
}

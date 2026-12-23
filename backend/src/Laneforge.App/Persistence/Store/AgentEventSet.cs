using Laneforge.App.Persistence.Connections;
using Laneforge.App.Sessions.Models;
using SQLite.Framework;

namespace Laneforge.App.Persistence.Store;

internal sealed class AgentEventSet(LaneforgeConnection connection, SQLiteTable<AgentEventRecord> table, StoreChanges changes)
    : StoreSet<AgentEventRecord>(table, changes)
{
    private const string InsertSql = $"""
        INSERT INTO {AgentEventTable.Name} ({AgentEventColumns.SessionId}, {AgentEventColumns.Sequence}, {AgentEventColumns.Kind}, {AgentEventColumns.Payload}, {AgentEventColumns.CreatedAt})
        VALUES (@session_id, @sequence, @kind, @payload, @created_at)
        RETURNING {AgentEventColumns.Id} AS Id;
        """;

    protected override void Insert(AgentEventRecord agentEvent)
    {
        var inserted = connection.Query<AgentEventInsertResult>(
            InsertSql,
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

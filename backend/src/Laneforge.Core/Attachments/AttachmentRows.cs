using Laneforge.Core.Attachments.Models;
using Laneforge.Core.Store.Sqlite;
using SQLite.Framework;

namespace Laneforge.Core.Attachments;

[SingletonService]
internal sealed class AttachmentRows(LaneforgeConnectionPool pool)
{
    private const string Columns = "id AS Id, blob_key AS BlobKey, name AS Name, media_type AS MediaType, size_bytes AS SizeBytes";

    public void Insert(StagedAttachment attachment, DateTimeOffset createdAt) =>
        Use(connection => connection.Execute(
            """
            INSERT INTO attachments (id, session_id, blob_key, name, media_type, size_bytes, created_at, committed_at)
            VALUES (@id, NULL, @blob_key, @name, @media_type, @size_bytes, @created_at, NULL);
            """,
            Id(attachment.Id),
            Text("@blob_key", attachment.BlobKey),
            Text("@name", attachment.Name),
            Text("@media_type", attachment.MediaType),
            new SQLiteParameter { Name = "@size_bytes", Value = attachment.SizeBytes },
            Text("@created_at", SqliteValues.FromTimestamp(createdAt))));

    public StagedAttachment? FindStaged(Guid id) =>
        Use(connection => connection.Query<AttachmentRow>(
                $"SELECT {Columns} FROM attachments WHERE id = @id AND session_id IS NULL;",
                Id(id))
            .Select(row => row.ToStaged())
            .SingleOrDefault());

    public StagedAttachment? Find(Guid sessionId, Guid id) =>
        Use(connection => connection.Query<AttachmentRow>(
                $"SELECT {Columns} FROM attachments WHERE id = @id AND session_id = @session_id;",
                Id(id),
                SessionId(sessionId))
            .Select(row => row.ToStaged())
            .SingleOrDefault());

    public bool Commit(Guid sessionId, IReadOnlyList<Guid> ids, DateTimeOffset committedAt) =>
        Use(connection =>
        {
            using var transaction = connection.BeginTransaction();
            foreach (var id in ids)
            {
                var updated = connection.Execute(
                    """
                    UPDATE attachments SET session_id = @session_id, committed_at = @committed_at
                    WHERE id = @id AND session_id IS NULL;
                    """,
                    Id(id),
                    SessionId(sessionId),
                    Text("@committed_at", SqliteValues.FromTimestamp(committedAt)));
                if (updated != 1)
                {
                    return false;
                }
            }

            transaction.Commit();
            return true;
        });

    public bool DeleteStaged(Guid id) =>
        Use(connection => connection.Execute("DELETE FROM attachments WHERE id = @id AND session_id IS NULL;", Id(id)) > 0);

    public void Delete(Guid sessionId, IEnumerable<Guid> ids) =>
        Use(connection =>
        {
            foreach (var id in ids)
            {
                connection.Execute("DELETE FROM attachments WHERE id = @id AND session_id = @session_id;", Id(id), SessionId(sessionId));
            }

            return 0;
        });

    public int DeleteStagedBefore(DateTimeOffset cutoff) =>
        Use(connection => connection.Execute(
            "DELETE FROM attachments WHERE session_id IS NULL AND created_at < @cutoff;",
            Text("@cutoff", SqliteValues.FromTimestamp(cutoff))));

    public IReadOnlySet<Guid> SessionIds() =>
        Use(connection => connection.Query<SessionIdRow>("SELECT id AS Id FROM agent_sessions;")
            .Select(row => Guid.Parse(row.Id))
            .ToHashSet());

    private T Use<T>(Func<LaneforgeConnection, T> action)
    {
        var connection = pool.Rent();
        try
        {
            return action(connection);
        }
        finally
        {
            pool.Return(connection);
        }
    }

    private static SQLiteParameter Id(Guid id) => Text("@id", SqliteValues.FromGuid(id));

    private static SQLiteParameter SessionId(Guid id) => Text("@session_id", SqliteValues.FromGuid(id));

    private static SQLiteParameter Text(string name, string value) => new() { Name = name, Value = value };
}

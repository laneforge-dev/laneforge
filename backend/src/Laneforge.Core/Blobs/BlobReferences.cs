using Laneforge.Core.Blobs.Models;
using Laneforge.Core.Store.Sqlite;

namespace Laneforge.Core.Blobs;

[SingletonService]
internal sealed class BlobReferences(LaneforgeConnectionPool pool)
{
    private const string ReferencedKeys = """
        SELECT blob_key AS BlobKey FROM attachments
        UNION
        SELECT blob_key AS BlobKey FROM session_media WHERE blob_key IS NOT NULL;
        """;

    public IReadOnlySet<string> Load()
    {
        var connection = pool.Rent();
        try
        {
            return connection.Query<BlobKeyRow>(ReferencedKeys).Select(row => row.BlobKey).ToHashSet(StringComparer.Ordinal);
        }
        finally
        {
            pool.Return(connection);
        }
    }
}

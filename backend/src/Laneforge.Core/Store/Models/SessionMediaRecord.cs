using Laneforge.Generators;

namespace Laneforge.Core.Store.Models;

[StoreTable("session_media")]
[StoreForeignKey(nameof(SessionId), typeof(AgentSession), OnDelete = StoreDelete.Cascade)]
[StoreIndex(nameof(SessionId), nameof(BlobKey), IsUnique = true)]
[StoreIndex(nameof(SessionId), nameof(Path), IsUnique = true)]
[StoreIndex(nameof(SessionId), nameof(EventSequence), Name = "ix_session_media_session_sequence")]
[StoreIndex(nameof(BlobKey))]
internal sealed class SessionMediaRecord
{
    public SessionMediaRecord()
    {
    }

    [StoreKey]
    public Guid Id { get; set; }

    public Guid SessionId { get; set; }

    public string Kind { get; set; } = "";

    public int Sources { get; set; }

    public string Name { get; set; } = "";

    public string MediaType { get; set; } = "";

    public long? SizeBytes { get; set; }

    public string? BlobKey { get; set; }

    public string? Path { get; set; }

    public string? Caption { get; set; }

    public long EventSequence { get; set; }

    public DateTimeOffset CreatedAt { get; set => field = value.ToUniversalTime(); }

    public DateTimeOffset UpdatedAt { get; set => field = value.ToUniversalTime(); }
}

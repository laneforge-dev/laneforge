using Laneforge.App.Sessions.Models;
using Laneforge.Contracts.Features.Media.Models;

namespace Laneforge.App.Media.Models;

[StoreTable("session_media")]
[StoreForeignKey(nameof(SessionId), typeof(AgentSessionRecord), OnDelete = StoreDelete.Cascade)]
[StoreIndex(nameof(SessionId), nameof(BlobId), IsUnique = true)]
[StoreIndex(nameof(SessionId), nameof(Path), IsUnique = true)]
[StoreIndex(nameof(SessionId), nameof(EventSequence))]
[StoreIndex(nameof(BlobId))]
internal sealed class SessionMediaRecord
{
    [StoreKey]
    public Guid Id { get; set; }

    public Guid SessionId { get; set; }

    public AgentMediaKindContract Kind { get; set; }

    public int Sources { get; set; }

    public string Name { get; set; } = "";

    public string MediaType { get; set; } = "";

    public long? SizeBytes { get; set; }

    public string? BlobId { get; set; }

    public string? Path { get; set; }

    public string? Caption { get; set; }

    public long EventSequence { get; set; }

    public DateTimeOffset CreatedAt { get; set => field = value.ToUniversalTime(); }

    public DateTimeOffset UpdatedAt { get; set => field = value.ToUniversalTime(); }
}

using Laneforge.App.Sessions.Models;
using Laneforge.Contracts.Media.Models;

namespace Laneforge.App.Media.Models;

[StoreTable("session_media")]
internal sealed class SessionMediaRecord
{
    public Guid Id { get; set; }

    [StoreForeignKey(typeof(AgentSessionRecord), OnDelete = StoreDelete.Cascade)]
    [StoreIndex(With = [nameof(BlobId)], IsUnique = true)]
    [StoreIndex(With = [nameof(Path)], IsUnique = true)]
    [StoreIndex(With = [nameof(EventSequence)])]
    public Guid SessionId { get; set; }

    public AgentMediaKindContract Kind { get; set; }

    public int Sources { get; set; }

    public string Name { get; set; } = "";

    public string MediaType { get; set; } = "";

    public long? SizeBytes { get; set; }

    [StoreIndex]
    public string? BlobId { get; set; }

    public string? Path { get; set; }

    public string? Caption { get; set; }

    public long EventSequence { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}

namespace Laneforge.Core.Store.Models;

internal sealed class SessionMediaRecord
{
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

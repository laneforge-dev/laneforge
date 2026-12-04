namespace Laneforge.Core.Store.Models;

internal sealed record ObservedLogCursor
{
    public ObservedLogCursor()
    {
    }

    public ObservedLogCursor(
        string path,
        Guid sessionId,
        long offset,
        long length,
        DateTimeOffset updatedAt,
        string? boundaryHash = null)
    {
        Path = path;
        SessionId = sessionId;
        Offset = offset;
        Length = length;
        UpdatedAt = updatedAt;
        BoundaryHash = boundaryHash;
    }

    public string Path { get; set; } = "";

    public Guid SessionId { get; set; }

    public long Offset { get; set; }

    public long Length { get; set; }

    public DateTimeOffset UpdatedAt { get; set => field = value.ToUniversalTime(); }

    public string? BoundaryHash { get; set; }
}

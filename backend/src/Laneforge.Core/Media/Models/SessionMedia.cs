namespace Laneforge.Core.Media.Models;

internal sealed record SessionMedia(
    Guid Id,
    Guid SessionId,
    MediaKind Kind,
    MediaSources Sources,
    string Name,
    string MediaType,
    long? SizeBytes,
    string? BlobKey,
    string? Path,
    string? Caption,
    long EventSequence,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

namespace Laneforge.Core.Media.Models;

internal sealed record PreparedMediaCapture(
    MediaCapture Capture,
    string Name,
    string MediaType,
    string? BlobKey = null,
    string? Path = null,
    long? SizeBytes = null);

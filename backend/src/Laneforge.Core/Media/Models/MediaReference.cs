namespace Laneforge.Core.Media.Models;

internal sealed record MediaReference(
    Guid Id,
    MediaKind Kind,
    MediaSources Sources,
    string Name,
    string MediaType,
    long? SizeBytes = null,
    string? Path = null,
    string? Caption = null,
    int? Line = null);

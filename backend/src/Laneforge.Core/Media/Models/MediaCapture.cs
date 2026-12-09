namespace Laneforge.Core.Media.Models;

internal sealed record MediaCapture(
    MediaKind Kind,
    MediaSources Source,
    string Name,
    string? MediaType = null,
    byte[]? Content = null,
    string? Path = null,
    string? Caption = null,
    int? Line = null,
    Guid? MediaId = null);

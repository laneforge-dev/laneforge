namespace Laneforge.Core.Media.Models;

internal sealed record MediaQuery(
    MediaKind? Kind = null,
    MediaSources Sources = MediaSources.None,
    string? Search = null,
    string? Before = null,
    Guid? Around = null,
    int Limit = 50);

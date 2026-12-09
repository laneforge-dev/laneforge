namespace Laneforge.Core.Media.Models;

internal sealed record MediaPage(IReadOnlyList<SessionMedia> Items, string? NextCursor, int Total);

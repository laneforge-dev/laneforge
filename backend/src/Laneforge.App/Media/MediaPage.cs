using Laneforge.App.Media.Models;

namespace Laneforge.App.Media;

internal sealed record MediaPage(IReadOnlyList<SessionMediaRecord> Items, string? NextCursor, int Total);

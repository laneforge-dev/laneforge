namespace Laneforge.Host.Features.Radar.Models;

internal sealed record LaneContentCacheEntry(string Key, string? Value, LaneFileStamp? Stamp, long Size);

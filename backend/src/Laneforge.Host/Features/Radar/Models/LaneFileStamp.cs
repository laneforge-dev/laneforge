namespace Laneforge.Host.Features.Radar.Models;

internal readonly record struct LaneFileStamp(DateTime LastWriteTimeUtc, long Length);

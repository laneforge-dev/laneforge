namespace Laneforge.Host.Features.Radar.Models;

internal sealed class RadarCacheEntry
{
    public SemaphoreSlim AnalysisLock { get; } = new(1, 1);

    public RadarSnapshotContract? LatestSnapshot { get; set; }

    public string? LatestFingerprint { get; set; }
}

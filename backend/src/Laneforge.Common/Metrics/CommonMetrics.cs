using System.Diagnostics.Metrics;

namespace Laneforge.Common.Metrics;

internal static class CommonMetrics
{
    public const string MeterName = "Laneforge.Common";
    public static readonly Meter Meter = new(MeterName);
    public static readonly UpDownCounter<long> BuffersOutstanding = Meter.CreateUpDownCounter<long>("laneforge.buffers.outstanding");
    public static readonly Counter<long> ProcessesStarted = Meter.CreateCounter<long>("laneforge.processes.started");
    public static readonly Counter<long> CacheHits = Meter.CreateCounter<long>("laneforge.cache.hits");
    public static readonly Counter<long> CacheMisses = Meter.CreateCounter<long>("laneforge.cache.misses");
}

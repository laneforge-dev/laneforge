namespace Laneforge.App.Persistence.Connections;

internal sealed class StoreOptions
{
    public const string Section = "Laneforge:App:Store";

    public const int MinCacheSizeKibibytes = 1024;
    public const int MaxCacheSizeKibibytes = 262_144;
    public const long MaxMmapSizeBytes = 1L << 30;
    public const long MinJournalSizeLimitBytes = 1L << 20;
    public const long MaxJournalSizeLimitBytes = 1L << 30;

    public static readonly TimeSpan MinBusyTimeout = TimeSpan.FromSeconds(1);
    public static readonly TimeSpan MaxBusyTimeout = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan MinOptimizeInterval = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan MaxOptimizeInterval = TimeSpan.FromDays(7);

    public int MaxIdleConnections { get; set; } = 4;

    public TimeSpan BusyTimeout { get; set; } = TimeSpan.FromSeconds(30);

    public int CacheSizeKibibytes { get; set; } = 16_384;

    public long MmapSizeBytes { get; set; } = 268_435_456;

    public long JournalSizeLimitBytes { get; set; } = 67_108_864;

    public TimeSpan OptimizeInterval { get; set; } = TimeSpan.FromHours(6);
}

namespace Laneforge.App.Workspaces.Radar;

internal sealed class RadarOptions
{
    public const string Section = "Laneforge:App:Radar";

    public static readonly TimeSpan MinFallbackInterval = TimeSpan.FromSeconds(1);
    public static readonly TimeSpan MaxFallbackInterval = TimeSpan.FromHours(1);
    public static readonly TimeSpan MaxWatchDebounce = TimeSpan.FromMinutes(1);
    public const int MaxReadParallelism = 32;

    public TimeSpan FallbackInterval { get; set; } = TimeSpan.FromSeconds(30);

    public TimeSpan WatchDebounce { get; set; } = TimeSpan.FromMilliseconds(300);

    public bool WatchFileSystem { get; set; } = true;

    public int ReadParallelism { get; set; } = Math.Clamp(Environment.ProcessorCount / 2, 2, 8);

    public int WatcherBufferSize { get; set; } = 64 * 1024;
}

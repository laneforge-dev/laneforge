namespace Laneforge.Host.Features.Radar.Options;

[Option]
internal sealed class RadarOptions
{
    public TimeSpan PollInterval { get; set; } = TimeSpan.FromSeconds(5);

    public TimeSpan WatchDebounce { get; set; } = TimeSpan.FromMilliseconds(300);

    public bool WatchFileSystem { get; set; } = true;

    public long ContentCacheBytes { get; set; } = 64L * 1024 * 1024;
}

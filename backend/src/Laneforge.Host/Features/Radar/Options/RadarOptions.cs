using System.ComponentModel.DataAnnotations;

#pragma warning disable IL2026

namespace Laneforge.Host.Features.Radar.Options;

internal sealed class RadarOptions
{
    public const string Section = nameof(RadarOptions);

    [Range(typeof(TimeSpan), "00:00:00.001", "01:00:00")]
    public TimeSpan PollInterval { get; set; } = TimeSpan.FromSeconds(5);

    [Range(typeof(TimeSpan), "00:00:00", "00:01:00")]
    public TimeSpan WatchDebounce { get; set; } = TimeSpan.FromMilliseconds(300);

    public bool WatchFileSystem { get; set; } = true;

    [Range(1, long.MaxValue)]
    public long ContentCacheBytes { get; set; } = 64L * 1024 * 1024;
}

#pragma warning restore IL2026

using System.ComponentModel.DataAnnotations;

#pragma warning disable IL2026

namespace Laneforge.Host.Features.LaneDeletions.Options;

internal sealed class LaneDeletionOptions
{
    public const string Section = nameof(LaneDeletionOptions);

    [Range(typeof(TimeSpan), "00:00:00.001", "01:00:00")]
    public TimeSpan CheckInterval { get; set; } = TimeSpan.FromSeconds(5);

    [Range(typeof(TimeSpan), "00:00:01", "1.00:00:00")]
    public TimeSpan QuietWindow { get; set; } = TimeSpan.FromMinutes(2);
}

#pragma warning restore IL2026

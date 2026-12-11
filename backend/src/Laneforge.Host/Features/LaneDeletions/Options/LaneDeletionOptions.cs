namespace Laneforge.Host.Features.LaneDeletions.Options;

[Option]
internal sealed class LaneDeletionOptions
{
    public TimeSpan CheckInterval { get; set; } = TimeSpan.FromSeconds(5);

    public TimeSpan QuietWindow { get; set; } = TimeSpan.FromMinutes(2);
}

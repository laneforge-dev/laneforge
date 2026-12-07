namespace Laneforge.Host.Features.UsageLimits.Options;

[Option]
internal sealed class UsageLimitsOptions
{
    public bool Enabled { get; set; } = true;

    public TimeSpan RefreshInterval { get; set; } = TimeSpan.FromMinutes(5);

    public TimeSpan MaximumBackoff { get; set; } = TimeSpan.FromMinutes(30);

    public TimeSpan ManualRefreshThrottle { get; set; } = TimeSpan.FromSeconds(30);

    public TimeSpan StaleAfter { get; set; } = TimeSpan.FromMinutes(15);

    public TimeSpan CheckInterval { get; set; } = TimeSpan.FromMinutes(1);
}

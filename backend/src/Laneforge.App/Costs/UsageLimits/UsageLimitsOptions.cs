namespace Laneforge.App.Costs.UsageLimits;

internal sealed class UsageLimitsOptions
{
    public const int MaximumBackoffExponent = 16;
    public const string Section = "Laneforge:App:UsageLimits";

    public bool Enabled { get; set; } = true;
    public TimeSpan RefreshInterval { get; set; } = TimeSpan.FromMinutes(5);
    public TimeSpan MaximumBackoff { get; set; } = TimeSpan.FromMinutes(30);
    public TimeSpan ManualRefreshThrottle { get; set; } = TimeSpan.FromSeconds(30);
    public TimeSpan StaleAfter { get; set; } = TimeSpan.FromMinutes(15);
    public TimeSpan CheckInterval { get; set; } = TimeSpan.FromMinutes(1);
    public TimeSpan ManualRefreshTimeout { get; set; } = TimeSpan.FromSeconds(30);
    public TimeSpan ResetRefreshDelay { get; set; } = TimeSpan.FromSeconds(30);

    public TimeSpan Backoff(int failures)
    {
        var factor = Math.Pow(2, Math.Min(failures, MaximumBackoffExponent));
        return RefreshInterval.TotalSeconds * factor >= MaximumBackoff.TotalSeconds
            ? MaximumBackoff
            : RefreshInterval * factor;
    }
}

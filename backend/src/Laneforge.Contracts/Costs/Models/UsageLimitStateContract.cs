namespace Laneforge.Contracts.Costs.Models;

public enum UsageLimitStateContract
{
    Available,
    Stale,
    SignedOut,
    ApiKey,
    Unsupported,
    Unavailable,
    RateLimited
}

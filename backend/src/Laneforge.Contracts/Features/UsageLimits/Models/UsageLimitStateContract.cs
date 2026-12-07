namespace Laneforge.Contracts.Features.UsageLimits.Models;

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

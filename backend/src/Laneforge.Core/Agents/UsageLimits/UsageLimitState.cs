namespace Laneforge.Core.Agents.UsageLimits;

internal enum UsageLimitState
{
    Available,
    SignedOut,
    ApiKey,
    Unsupported,
    Unavailable,
    RateLimited
}

namespace Laneforge.Agents.Models.UsageLimits;

[EnumText]
public enum UsageLimitState
{
    [Text("available")] Available,
    [Text("signed-out")] SignedOut,
    [Text("api-key")] ApiKey,
    [Text("unsupported")] Unsupported,
    [Text("unavailable")] Unavailable,
    [Text("rate-limited")] RateLimited
}

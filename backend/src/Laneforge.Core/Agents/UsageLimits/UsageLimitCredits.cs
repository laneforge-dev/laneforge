namespace Laneforge.Core.Agents.UsageLimits;

internal sealed record UsageLimitCredits(bool HasCredits, bool Unlimited, string? Balance);

namespace Laneforge.Agents.Models.UsageLimits;

public sealed record UsageLimitCredits(bool HasCredits, bool Unlimited, string? Balance);

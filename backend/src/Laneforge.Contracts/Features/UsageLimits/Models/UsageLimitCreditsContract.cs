namespace Laneforge.Contracts.Features.UsageLimits.Models;

public sealed record UsageLimitCreditsContract(bool HasCredits, bool Unlimited, string? Balance);

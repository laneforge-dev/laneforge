namespace Laneforge.Contracts.Costs.Models;

public sealed record UsageLimitCreditsContract(bool HasCredits, bool Unlimited, string? Balance);

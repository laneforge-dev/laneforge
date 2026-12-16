namespace Laneforge.Contracts.AgentCatalog.Models;

public sealed record GitHubToolContract(bool Found, string? Version, bool SignedIn, string? Account);

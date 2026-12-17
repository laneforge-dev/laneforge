namespace Laneforge.Git.Models.GitHub;

public sealed record GitHubInstallation(bool Found, string? Version, bool SignedIn, string? Account);

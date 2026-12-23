namespace Laneforge.Git.Models.Installation;

public sealed record GitInstallation(GitReadiness Readiness, string? ExecutablePath, Version? Version, Version MinimumVersion, DisplayText Message);

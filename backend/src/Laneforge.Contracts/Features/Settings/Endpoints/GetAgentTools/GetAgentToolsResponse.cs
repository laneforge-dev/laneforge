using Laneforge.Contracts.Features.Settings.Models;

namespace Laneforge.Contracts.Features.Settings.Endpoints.GetAgentTools;

public sealed record GetAgentToolsResponse(
    string? ClaudePath,
    string? CodexPath,
    CodexLoginStatusContract CodexLogin,
    string? ClaudeVersion = null,
    string? CodexVersion = null,
    string? GitHubCliPath = null,
    string? GitHubCliVersion = null,
    bool? GitHubAuthenticated = null);

namespace Laneforge.Host.Features.Agents.Models;

internal sealed record ObservedLogHead(
    AgentVendor Vendor,
    string Path,
    string ExternalSessionId,
    string? Cwd,
    string? Title,
    DateTimeOffset LastActivityAt,
    string? Branch = null,
    string? FirstPrompt = null);

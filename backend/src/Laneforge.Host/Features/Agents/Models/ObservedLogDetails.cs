namespace Laneforge.Host.Features.Agents.Models;

internal sealed record ObservedLogDetails(
    ObservedLogHead Head,
    string? FirstPrompt,
    int MessageCount,
    string? Model,
    bool Truncated);

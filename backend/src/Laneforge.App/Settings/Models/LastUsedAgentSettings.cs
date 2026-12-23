namespace Laneforge.App.Settings.Models;

internal sealed record LastUsedAgentSettings
{
    public string? AgentId { get; init; }
    public string? Model { get; init; }
    public string? Effort { get; init; }
}

namespace Laneforge.Agents.Models.Sessions;

public sealed record AgentSessionOptions(string WorkingDirectory, string Mode, AgentSettings Settings)
{
    public string? AttachmentDirectory { get; init; }

    public string? Model { get; init; }

    public string? Effort { get; init; }

    public double? ResumedTotalCostUsd { get; init; }
}

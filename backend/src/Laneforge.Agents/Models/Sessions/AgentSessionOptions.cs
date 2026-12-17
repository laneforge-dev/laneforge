namespace Laneforge.Agents.Models.Sessions;

public sealed record AgentSessionOptions(string WorkingDirectory, string Mode, AgentSettings Settings)
{
    public bool ConciseResponses { get; init; }
    public bool CompactCommandOutput { get; init; }
    public string? AttachmentDirectory { get; init; }
}

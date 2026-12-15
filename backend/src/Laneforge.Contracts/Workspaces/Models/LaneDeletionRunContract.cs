namespace Laneforge.Contracts.Workspaces.Models;

public sealed record LaneDeletionRunContract(
    Guid Id,
    string AgentId,
    string? Title,
    bool Running,
    IReadOnlyList<string> Transcripts,
    IReadOnlyList<string> AgentFiles,
    int Attachments);

namespace Laneforge.Core.Agents.Models;

internal sealed record AgentStartRequest(
    string WorkingDirectory,
    string Mode,
    string? ResumeSessionId,
    bool ConciseResponses = false,
    bool CompactCommandOutput = false,
    string? AttachmentDirectory = null);

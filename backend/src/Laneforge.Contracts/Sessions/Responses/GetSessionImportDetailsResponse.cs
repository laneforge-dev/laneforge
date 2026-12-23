namespace Laneforge.Contracts.Sessions.Responses;

public sealed record GetSessionImportDetailsResponse(
    string AgentId,
    string ExternalSessionId,
    string? Title,
    string? FirstPrompt,
    int MessageCount,
    string? Model,
    string? Cwd,
    string? Branch,
    string TranscriptPath,
    DateTimeOffset LastActivityAt,
    bool Truncated);

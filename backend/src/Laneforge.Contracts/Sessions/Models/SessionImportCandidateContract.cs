namespace Laneforge.Contracts.Sessions.Models;

public sealed record SessionImportCandidateContract(
    string AgentId,
    string ExternalSessionId,
    string? Title,
    DateTimeOffset LastActivityAt,
    bool Imported,
    Guid? SessionId,
    string? Branch,
    string? FirstPrompt);

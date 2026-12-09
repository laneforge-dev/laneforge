namespace Laneforge.Contracts.Features.Media.Models;

public sealed record AgentMediaContract(
    Guid Id,
    Guid SessionId,
    AgentMediaKindContract Kind,
    IReadOnlyList<AgentMediaSourceContract> Sources,
    string Name,
    string MediaType,
    long? SizeBytes,
    string? Path,
    string? Caption,
    long EventSequence,
    DateTimeOffset CreatedAt,
    bool Missing);

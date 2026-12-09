namespace Laneforge.Contracts.Features.Media.Models;

public sealed record AgentMediaReferenceContract(
    Guid Id,
    AgentMediaKindContract Kind,
    IReadOnlyList<AgentMediaSourceContract> Sources,
    string Name,
    string MediaType,
    long? SizeBytes,
    string? Path,
    string? Caption,
    int? Line);

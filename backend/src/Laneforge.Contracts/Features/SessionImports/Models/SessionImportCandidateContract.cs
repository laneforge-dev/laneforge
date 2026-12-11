using Laneforge.Contracts.Features.Agents.Models;

namespace Laneforge.Contracts.Features.SessionImports.Models;

public sealed record SessionImportCandidateContract(
    AgentVendorContract Vendor,
    string ExternalSessionId,
    string? Title,
    DateTimeOffset LastActivityAt,
    bool Imported,
    Guid? SessionId,
    string? Branch = null,
    string? FirstPrompt = null);

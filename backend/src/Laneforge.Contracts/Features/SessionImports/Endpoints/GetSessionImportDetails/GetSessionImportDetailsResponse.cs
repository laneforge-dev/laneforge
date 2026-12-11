using Laneforge.Contracts.Features.Agents.Models;

namespace Laneforge.Contracts.Features.SessionImports.Endpoints.GetSessionImportDetails;

public sealed record GetSessionImportDetailsResponse(
    AgentVendorContract Vendor,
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

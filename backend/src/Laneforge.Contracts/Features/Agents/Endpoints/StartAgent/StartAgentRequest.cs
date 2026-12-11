using Laneforge.Contracts.Features.Agents.Models;

namespace Laneforge.Contracts.Features.Agents.Endpoints.StartAgent;

public sealed record StartAgentRequest(
    AgentVendorContract? Vendor,
    Guid RepositoryId,
    string LaneName,
    string Prompt,
    string? Mode = null,
    bool? ConciseResponses = null,
    bool? CompactCommandOutput = null,
    string? BaseBranch = null,
    IReadOnlyList<Guid>? AttachmentIds = null,
    bool? ExistingLane = null);

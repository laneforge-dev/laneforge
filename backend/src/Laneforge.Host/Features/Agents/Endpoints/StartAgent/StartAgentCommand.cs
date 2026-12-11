namespace Laneforge.Host.Features.Agents.Endpoints.StartAgent;

internal sealed record StartAgentCommand(
    AgentVendorContract? Vendor,
    Guid RepositoryId,
    string LaneName,
    string Prompt,
    string? Mode,
    bool? ConciseResponses,
    bool? CompactCommandOutput,
    string? BaseBranch,
    IReadOnlyList<Guid> AttachmentIds,
    bool ExistingLane = false) : ICommand<AgentSessionContract>;

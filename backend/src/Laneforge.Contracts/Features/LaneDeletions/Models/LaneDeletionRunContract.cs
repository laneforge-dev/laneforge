using Laneforge.Contracts.Features.Agents.Models;

namespace Laneforge.Contracts.Features.LaneDeletions.Models;

public sealed record LaneDeletionRunContract(
    Guid Id,
    AgentVendorContract Vendor,
    string? Title,
    bool Running,
    IReadOnlyList<string> Transcripts,
    IReadOnlyList<string> AgentFiles,
    int Attachments);

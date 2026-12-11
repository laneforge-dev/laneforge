using Laneforge.Contracts.Features.Agents.Models;

namespace Laneforge.Contracts.Features.SessionImports.Models;

public sealed record SessionImportSkipContract(
    AgentVendorContract Vendor,
    string ExternalSessionId,
    SessionImportSkipReasonContract Reason);

using Laneforge.Contracts.Features.Agents.Models;

namespace Laneforge.Contracts.Features.SessionImports.Models;

public sealed record SessionImportKeyContract(AgentVendorContract Vendor, string ExternalSessionId);

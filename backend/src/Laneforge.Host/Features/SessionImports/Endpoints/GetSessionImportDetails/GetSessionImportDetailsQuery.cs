using Laneforge.Contracts.Features.Agents.Models;
using Laneforge.Contracts.Features.SessionImports.Endpoints.GetSessionImportDetails;

namespace Laneforge.Host.Features.SessionImports.Endpoints.GetSessionImportDetails;

internal sealed record GetSessionImportDetailsQuery(AgentVendorContract Vendor, string ExternalSessionId)
    : IQuery<GetSessionImportDetailsResponse>;

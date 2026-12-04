using System.Net;

namespace Laneforge.Host.Features.Agents.Exceptions;

internal sealed class AgentVendorNotSupportedException(AgentVendor vendor)
    : LaneforgeHostException(
        "Agent vendor not supported",
        $"Starting '{vendor}' agents is not supported yet.",
        ErrorCodes.AgentVendorNotSupported,
        HttpStatusCode.BadRequest);

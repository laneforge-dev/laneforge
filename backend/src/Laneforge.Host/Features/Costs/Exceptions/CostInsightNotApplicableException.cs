using System.Net;

namespace Laneforge.Host.Features.Costs.Exceptions;

internal sealed class CostInsightNotApplicableException(string kind)
    : LaneforgeHostException(
        "Insight cannot be applied",
        $"The insight '{kind}' does not map to a setting.",
        ErrorCodes.CostInsightNotApplicable,
        HttpStatusCode.NotFound);

using Laneforge.Contracts.Diagnostics.Responses;
using Laneforge.Server.Endpoints;
using Laneforge.Server.Security;
using Microsoft.AspNetCore.Mvc;

namespace Laneforge.Server.Diagnostics;

internal static class DiagnosticsEndpoints
{
    public static IEndpointRouteBuilder MapDiagnosticsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet(ApiRoutes.Diagnostics.Metrics, static ([FromServices] MetricsCollector collector, [FromServices] TimeProvider time) =>
                TypedResults.Ok(new GetMetricsResponse(time.GetUtcNow(), collector.Snapshot())))
            .WithName("GetMetrics")
            .WithTags("Diagnostics")
            .Produces<GetMetricsResponse>()
            .ProducesStandardErrors()
            .RequireClient(ClientKind.Ui);
        return app;
    }
}

using Laneforge.Contracts.Features.Health.Endpoints.GetHealth;
using Laneforge.Server.Endpoints;
using Laneforge.Server.Security;
using Microsoft.AspNetCore.Mvc;

namespace Laneforge.Server.Health;

internal static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet(ApiRoutes.Health.Status, static ([FromServices] IOptions<HealthOptions> options) =>
                TypedResults.Ok(new GetHealthResponse("ok", options.Value.Version)))
            .WithName("GetHealth")
            .WithTags("Health")
            .Produces<GetHealthResponse>()
            .ProducesStandardErrors()
            .RequireClient(ClientKind.Ui | ClientKind.Cli);
        return app;
    }
}

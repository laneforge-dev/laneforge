using Laneforge.Contracts.Features.Agents.Models;
using Laneforge.Contracts.Features.SessionImports.Endpoints.GetSessionImportDetails;

namespace Laneforge.Host.Features.SessionImports.Endpoints.GetSessionImportDetails;

internal sealed class GetSessionImportDetailsEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.SessionImports.Details,
                async (
                    [FromRoute] AgentVendorContract vendor,
                    [FromRoute] string externalSessionId,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new GetSessionImportDetailsQuery(vendor, externalSessionId), cancellationToken)))
            .WithName("GetSessionImportDetails")
            .WithTags("SessionImports")
            .Produces<GetSessionImportDetailsResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesStandardErrors();
    }
}

using Laneforge.Contracts.Features.SessionImports.Endpoints.ScanSessions;

namespace Laneforge.Host.Features.SessionImports.Endpoints.ScanSessions;

internal sealed class ScanSessionsEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.SessionImports.Collection,
                async ([FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new ScanSessionsQuery(), cancellationToken)))
            .WithName("ScanSessions")
            .WithTags("SessionImports")
            .Produces<ScanSessionsResponse>()
            .ProducesStandardErrors();
    }
}

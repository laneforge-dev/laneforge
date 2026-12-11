using Laneforge.Contracts.Features.SessionImports.Endpoints.ImportSessions;

namespace Laneforge.Host.Features.SessionImports.Endpoints.ImportSessions;

internal sealed class ImportSessionsEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.SessionImports.Collection,
                async (
                    [FromBody] ImportSessionsRequest request,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new ImportSessionsCommand(request.Sessions ?? []), cancellationToken)))
            .WithName("ImportSessions")
            .WithTags("SessionImports")
            .Produces<ImportSessionsResponse>()
            .ProducesStandardErrors();
    }
}

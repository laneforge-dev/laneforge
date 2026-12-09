using Laneforge.Contracts.Features.Share.Endpoints.ShareFile;

namespace Laneforge.Host.Features.Share.Endpoints.ShareFile;

internal sealed class ShareFileEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Hooks.ShareFile,
                async (
                    [FromBody] ShareFileRequest request,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await mediator.Send(new ShareFileCommand(request), cancellationToken)))
            .Produces<ShareFileResponse>()
            .WithName("ShareFile")
            .WithTags("Hooks")
            .ProducesStandardErrors();
    }
}

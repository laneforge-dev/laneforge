namespace Laneforge.Host.Features.Attachments.Endpoints.DeleteAttachment;

internal sealed class DeleteAttachmentEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapDelete(
                ApiRoutes.Attachments.ById,
                async (
                    [FromRoute] Guid attachmentId,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                {
                    await mediator.Send(new DeleteAttachmentCommand(attachmentId), cancellationToken);
                    return TypedResults.NoContent();
                })
            .WithName("DeleteAttachment")
            .WithTags("Attachments")
            .Produces(StatusCodes.Status204NoContent);
    }
}

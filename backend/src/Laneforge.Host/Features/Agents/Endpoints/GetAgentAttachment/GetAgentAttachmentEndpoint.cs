using Laneforge.Core.Attachments;
using Laneforge.Core.Attachments.Models;

namespace Laneforge.Host.Features.Agents.Endpoints.GetAgentAttachment;

internal sealed class GetAgentAttachmentEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapGet(
                ApiRoutes.Agents.Attachment,
                async (
                    [FromRoute] Guid agentId,
                    [FromRoute] Guid attachmentId,
                    HttpResponse response,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                {
                    var (attachment, content) = await mediator.Send(new GetAgentAttachmentQuery(agentId, attachmentId), cancellationToken);
                    response.Headers.XContentTypeOptions = "nosniff";
                    return TypedResults.Stream(
                        content,
                        attachment.Kind == AttachmentKind.Image ? attachment.MediaType : AttachmentMediaTypes.Unknown,
                        attachment.Name,
                        enableRangeProcessing: true);
                })
            .WithName("GetAgentAttachment")
            .WithTags("Agents")
            .Produces(StatusCodes.Status200OK)
            .ProducesStandardErrors(StatusCodes.Status404NotFound);
    }
}

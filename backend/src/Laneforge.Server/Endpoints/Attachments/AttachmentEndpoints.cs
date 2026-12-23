using Laneforge.App.Attachments.DeleteStaged;
using Laneforge.App.Attachments.Get;
using Laneforge.App.Attachments.Upload;
using Laneforge.Contracts.Attachments.Responses;
using Laneforge.Server.Security;
using Mediator;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;

namespace Laneforge.Server.Endpoints.Attachments;

internal static class AttachmentEndpoints
{
    private const string OctetStream = "application/octet-stream";

    public static IEndpointRouteBuilder MapAttachmentEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(ApiRoutes.Attachments.Collection, static async (HttpRequest request, [FromQuery] string? name, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                {
                    if (request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } bodySize)
                    {
                        bodySize.MaxRequestBodySize = UploadAttachmentCommand.MaxFileBytes + 1;
                    }

                    var uploaded = await mediator.Send(new UploadAttachmentCommand(name, request.ContentType, request.ContentLength, request.Body), cancellationToken);
                    return TypedResults.Created(ApiRoutes.Attachments.ById.Replace("{attachmentId}", uploaded.Id.ToString(), StringComparison.Ordinal), uploaded);
                })
            .WithName("UploadAttachment").WithTags("Attachments").Produces<UploadAttachmentResponse>(StatusCodes.Status201Created).ProducesStandardErrors(StatusCodes.Status400BadRequest).RequireClient(ClientKind.Ui);

        endpoints.MapDelete(ApiRoutes.Attachments.ById, static async ([FromRoute] Guid attachmentId, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                {
                    await mediator.Send(new DeleteStagedAttachmentCommand(attachmentId), cancellationToken);
                    return TypedResults.NoContent();
                })
            .WithName("DeleteAttachment").WithTags("Attachments").Produces(StatusCodes.Status204NoContent).ProducesStandardErrors().RequireClient(ClientKind.Ui);

        endpoints.MapGet(AgentRoute.Typed(ApiRoutes.Agents.Attachment), static async ([FromRoute] Guid agentId, [FromRoute] Guid attachmentId, HttpResponse response, [FromServices] IMediator mediator, CancellationToken cancellationToken) =>
                {
                    var attachment = await mediator.Send(new GetAgentAttachmentQuery(agentId, attachmentId), cancellationToken);
                    response.Headers.XContentTypeOptions = "nosniff";
                    return TypedResults.Stream(attachment.Content, attachment.IsImage ? attachment.MediaType : OctetStream, attachment.Name, enableRangeProcessing: true);
                })
            .WithName("GetAgentAttachment").WithTags("Attachments").Produces(StatusCodes.Status200OK).ProducesStandardErrors(StatusCodes.Status404NotFound).RequireClient(ClientKind.Ui);

        return endpoints;
    }
}

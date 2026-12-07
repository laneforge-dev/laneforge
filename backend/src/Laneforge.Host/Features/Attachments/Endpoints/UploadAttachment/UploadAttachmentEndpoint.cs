using Laneforge.Contracts.Features.Attachments.Endpoints.UploadAttachment;
using Laneforge.Core.Attachments;
using Laneforge.Core.Attachments.Exceptions;
using Microsoft.AspNetCore.Http.Features;

namespace Laneforge.Host.Features.Attachments.Endpoints.UploadAttachment;

internal sealed class UploadAttachmentEndpoint : IEndpoint
{
    public void MapEndpoint(WebApplication app)
    {
        app.MapPost(
                ApiRoutes.Attachments.Collection,
                async (
                    HttpRequest request,
                    [FromQuery] string? name,
                    [FromServices] IMediator mediator,
                    CancellationToken cancellationToken) =>
                {
                    if (request.ContentLength > AttachmentLimits.MaxFileBytes)
                    {
                        throw new AttachmentRejectedException(
                            $"{AttachmentFileNames.Sanitize(name)} is larger than {AttachmentSizes.Format(AttachmentLimits.MaxFileBytes)}, the limit for one file.");
                    }

                    if (request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } bodySize)
                    {
                        bodySize.MaxRequestBodySize = AttachmentLimits.MaxFileBytes + 1;
                    }

                    var uploaded = await mediator.Send(
                        new UploadAttachmentCommand(name, request.ContentType, request.Body),
                        cancellationToken);
                    return TypedResults.Created(ApiRoutes.Attachments.ById.Replace("{attachmentId}", uploaded.Id.ToString()), uploaded);
                })
            .WithName("UploadAttachment")
            .WithTags("Attachments")
            .Produces<UploadAttachmentResponse>(StatusCodes.Status201Created)
            .ProducesStandardErrors(StatusCodes.Status400BadRequest);
    }
}

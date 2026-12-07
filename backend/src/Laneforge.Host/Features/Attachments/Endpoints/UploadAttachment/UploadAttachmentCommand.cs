using Laneforge.Contracts.Features.Attachments.Endpoints.UploadAttachment;

namespace Laneforge.Host.Features.Attachments.Endpoints.UploadAttachment;

internal sealed record UploadAttachmentCommand(string? Name, string? MediaType, Stream Content) : ICommand<UploadAttachmentResponse>;

namespace Laneforge.Host.Features.Attachments.Endpoints.DeleteAttachment;

internal sealed record DeleteAttachmentCommand(Guid AttachmentId) : ICommand;

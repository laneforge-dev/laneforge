using Mediator;

namespace Laneforge.App.Attachments.DeleteStaged;

public sealed record DeleteStagedAttachmentCommand(Guid AttachmentId) : ICommand;

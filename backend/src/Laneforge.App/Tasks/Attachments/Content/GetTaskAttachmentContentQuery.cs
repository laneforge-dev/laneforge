using Laneforge.App.Attachments.Get;
using Mediator;

namespace Laneforge.App.Tasks.Attachments.Content;

public sealed record GetTaskAttachmentContentQuery(Guid TaskId, Guid AttachmentId) : IQuery<AttachmentContent>;

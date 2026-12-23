using Mediator;

namespace Laneforge.App.Attachments.Get;

public sealed record GetAgentAttachmentQuery(Guid SessionId, Guid AttachmentId) : IQuery<AttachmentContent>;

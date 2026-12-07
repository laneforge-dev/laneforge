using Laneforge.Core.Attachments;
using Laneforge.Core.Attachments.Models;
using Laneforge.Host.Features.Attachments.Exceptions;

namespace Laneforge.Host.Features.Agents.Endpoints.GetAgentAttachment;

internal sealed class GetAgentAttachmentQueryHandler(AttachmentStore attachments)
    : IQueryHandler<GetAgentAttachmentQuery, StoredAttachment>
{
    public ValueTask<StoredAttachment> Handle(GetAgentAttachmentQuery query, CancellationToken cancellationToken) =>
        ValueTask.FromResult(
            attachments.Find(query.AgentId, query.AttachmentId) ?? throw new AttachmentNotFoundException(query.AttachmentId));
}

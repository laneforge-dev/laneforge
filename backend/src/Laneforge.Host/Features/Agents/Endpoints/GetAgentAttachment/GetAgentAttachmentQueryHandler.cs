using Laneforge.Core.Attachments;
using Laneforge.Core.Attachments.Models;
using Laneforge.Host.Features.Attachments.Exceptions;

namespace Laneforge.Host.Features.Agents.Endpoints.GetAgentAttachment;

internal sealed class GetAgentAttachmentQueryHandler(AttachmentStore attachments)
    : IQueryHandler<GetAgentAttachmentQuery, AttachmentContent>
{
    public async ValueTask<AttachmentContent> Handle(GetAgentAttachmentQuery query, CancellationToken cancellationToken) =>
        await attachments.OpenAsync(query.AgentId, query.AttachmentId, cancellationToken)
        ?? throw new AttachmentNotFoundException(query.AttachmentId);
}

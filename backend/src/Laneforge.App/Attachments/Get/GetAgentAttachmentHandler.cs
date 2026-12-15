using Laneforge.App.Abstraction.Persistence;
using Mediator;

namespace Laneforge.App.Attachments.Get;

internal sealed class GetAgentAttachmentHandler(ILaneforgeStore store, AttachmentStore attachments)
    : IQueryHandler<GetAgentAttachmentQuery, AttachmentContent>
{
    public async ValueTask<AttachmentContent> Handle(GetAgentAttachmentQuery query, CancellationToken cancellationToken) =>
        await attachments.OpenAsync(store, query.SessionId, query.AttachmentId, cancellationToken)
        ?? throw new AttachmentNotFoundException(query.AttachmentId);
}

using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Attachments;
using Laneforge.App.Attachments.Get;
using Mediator;

namespace Laneforge.App.Tasks.Attachments.Content;

internal sealed class GetTaskAttachmentContentHandler(ILaneforgeStore store, AttachmentStore attachments)
    : IQueryHandler<GetTaskAttachmentContentQuery, AttachmentContent>
{
    public async ValueTask<AttachmentContent> Handle(GetTaskAttachmentContentQuery query, CancellationToken cancellationToken) =>
        await attachments.OpenForTaskAsync(store, query.TaskId, query.AttachmentId, cancellationToken)
        ?? throw new AttachmentNotFoundException(query.AttachmentId);
}

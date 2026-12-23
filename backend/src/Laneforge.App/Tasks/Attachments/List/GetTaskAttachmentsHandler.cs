using Laneforge.App.Abstraction.Attachments;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Mappers;
using Laneforge.App.Tasks.Persistence;
using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Attachments.List;

internal sealed class GetTaskAttachmentsHandler(ILaneforgeStore store, IAttachmentLinks links) : IQueryHandler<GetTaskAttachmentsQuery, IReadOnlyList<TaskAttachmentContract>>
{
    public async ValueTask<IReadOnlyList<TaskAttachmentContract>> Handle(GetTaskAttachmentsQuery query, CancellationToken cancellationToken)
    {
        var task = await store.Tasks.GetAsync(query.TaskId, cancellationToken);
        var linked = await links.ListForTaskAsync(store, task.Id, cancellationToken);
        var result = new List<TaskAttachmentContract>(linked.Count);
        foreach (var attachment in linked)
        {
            result.Add(Mapper.Map(attachment));
        }

        return result;
    }
}

using Laneforge.Agents.Models.Sessions;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Attachments.Models;

namespace Laneforge.App.Abstraction.Attachments;

internal interface IAttachmentLinks
{
    Task<IReadOnlyList<AgentAttachment>> LinkToSessionAsync(IUnitOfWork work, Guid sessionId, IReadOnlyList<Guid> attachmentIds, CancellationToken cancellationToken);

    Task LinkToTaskAsync(IUnitOfWork work, Guid taskId, Guid attachmentId, CancellationToken cancellationToken);

    Task<bool> UnlinkFromTaskAsync(IUnitOfWork work, Guid taskId, Guid attachmentId, CancellationToken cancellationToken);

    Task<IReadOnlyList<LinkedAttachment>> ListForTaskAsync(ILaneforgeStore store, Guid taskId, CancellationToken cancellationToken);
}

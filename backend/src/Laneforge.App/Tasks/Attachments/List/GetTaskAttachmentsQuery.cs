using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Attachments.List;

public sealed record GetTaskAttachmentsQuery(Guid TaskId) : IQuery<IReadOnlyList<TaskAttachmentContract>>;

using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Attachments.Delete;

public sealed record DeleteTaskAttachmentCommand(Guid TaskId, Guid AttachmentId) : ICommand<TaskContract>;

using Laneforge.App.Abstraction.Persistence;
using Mediator;

namespace Laneforge.App.Attachments.DeleteStaged;

internal sealed class DeleteStagedAttachmentHandler(AttachmentStore attachments, IUnitOfWorkFactory units)
    : ICommandHandler<DeleteStagedAttachmentCommand>
{
    public async ValueTask<Unit> Handle(DeleteStagedAttachmentCommand command, CancellationToken cancellationToken)
    {
        await using var work = units.Begin();
        if (await attachments.DeleteStagedAsync(work, command.AttachmentId, cancellationToken))
        {
            await work.CommitAsync(cancellationToken);
        }

        return Unit.Value;
    }
}

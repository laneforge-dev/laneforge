using Laneforge.App.Abstraction.Live;
using Mediator;

namespace Laneforge.App.Live.Hooks;

internal sealed class HandleHookCommandHandler : ICommandHandler<HandleHookCommand, HookReply>
{
    public ValueTask<HookReply> Handle(HandleHookCommand command, CancellationToken cancellationToken) =>
        ValueTask.FromResult(new HookReply(HookReplyStatus.Default, null));
}

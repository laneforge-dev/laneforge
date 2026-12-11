using Laneforge.Core.Abstraction.Events;
using Laneforge.Core.Agents.Models;
using Laneforge.Host.Features.Agents.Events;

namespace Laneforge.Host.IntegrationTests.Infrastructure;

internal sealed class HoldingAgentTextHandler(TimeSpan hold) : IEventHandler<AgentEventRecorded>
{
    private static readonly string TextKind = AgentEventKindText.ToText(AgentEventKind.Text);

    private readonly TaskCompletionSource _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task Entered => _entered.Task;

    public async ValueTask HandleAsync(AgentEventRecorded @event, CancellationToken cancellationToken)
    {
        if (@event.Record.Kind != TextKind || !_entered.TrySetResult())
        {
            return;
        }

        await Task.Delay(hold, CancellationToken.None);
    }
}

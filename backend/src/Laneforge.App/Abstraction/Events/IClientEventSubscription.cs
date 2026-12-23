using Laneforge.App.Events;

namespace Laneforge.App.Abstraction.Events;

public interface IClientEventSubscription : IDisposable
{
    ValueTask<ClientEventWait> WaitAsync(TimeSpan heartbeat, CancellationToken cancellationToken);

    bool TryRead(out ClientEventFrame frame);
}

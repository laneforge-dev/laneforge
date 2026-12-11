using System.Threading.Channels;

namespace Laneforge.Host.Features.LaneDeletions.Services;

[SingletonService]
internal sealed class LaneDeletionSignals
{
    private readonly Channel<Guid> _requests = Channel.CreateUnbounded<Guid>(new UnboundedChannelOptions { SingleReader = true });

    public SemaphoreSlim Lock { get; } = new(1, 1);

    public ChannelReader<Guid> Requests => _requests.Reader;

    public void Request(Guid deletionId) => _requests.Writer.TryWrite(deletionId);
}

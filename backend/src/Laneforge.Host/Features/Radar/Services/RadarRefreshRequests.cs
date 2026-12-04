using System.Collections.Concurrent;
using System.Threading.Channels;

namespace Laneforge.Host.Features.Radar.Services;

[SingletonService]
internal sealed class RadarRefreshRequests
{
    private readonly ConcurrentDictionary<Guid, byte> _pending = new();
    private readonly Channel<bool> _signal = Channel.CreateBounded<bool>(
        new BoundedChannelOptions(1)
        {
            FullMode = BoundedChannelFullMode.DropWrite,
            SingleReader = true,
            SingleWriter = false
        });

    public void Request(Guid repositoryId)
    {
        if (_pending.TryAdd(repositoryId, 0))
        {
            _signal.Writer.TryWrite(true);
        }
    }

    public async IAsyncEnumerable<Guid> ReadAllAsync(
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        while (await _signal.Reader.WaitToReadAsync(cancellationToken))
        {
            _signal.Reader.TryRead(out _);
            foreach (var repositoryId in _pending.Keys)
            {
                if (_pending.TryRemove(repositoryId, out _))
                {
                    yield return repositoryId;
                }
            }
        }
    }
}

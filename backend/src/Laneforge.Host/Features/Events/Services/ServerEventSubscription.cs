using System.Net.ServerSentEvents;
using System.Threading.Channels;

namespace Laneforge.Host.Features.Events.Services;

internal sealed class ServerEventSubscription(Action<ServerEventSubscription> onDispose) : IDisposable
{
    private const int Capacity = 256;
    private int _disposed;

    private readonly Channel<SseItem<string>> _channel = Channel.CreateBounded<SseItem<string>>(
        new BoundedChannelOptions(Capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false
        });

    public void Publish(SseItem<string> item)
    {
        if (!_channel.Writer.TryWrite(item))
        {
            Dispose();
        }
    }

    public bool TryRead(out SseItem<string> item) => _channel.Reader.TryRead(out item);

    public async ValueTask<bool> WaitAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _channel.Reader.WaitToReadAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _channel.Writer.TryComplete();
        onDispose(this);
    }
}

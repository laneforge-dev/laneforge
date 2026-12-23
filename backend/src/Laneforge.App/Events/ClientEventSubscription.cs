using System.Text.Json;
using System.Threading.Channels;
using Laneforge.App.Abstraction.Events;
using Laneforge.App.Metrics;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Json;

namespace Laneforge.App.Events;

internal sealed class ClientEventSubscription(ClientEventStream owner, int capacity, TimeProvider time) : IClientEventSubscription
{
    private static readonly ClientEventFrame Resync =
        new(null, ClientEventTypes.Resync, JsonSerializer.SerializeToUtf8Bytes(new ResyncEvent(), ContractsJsonContext.Default.ResyncEvent));

    private readonly Channel<ClientEventFrame> _queue = Channel.CreateBounded<ClientEventFrame>(new BoundedChannelOptions(capacity)
    {
        FullMode = BoundedChannelFullMode.Wait,
        SingleReader = true,
        SingleWriter = true
    });

    private CancellationTokenSource? _timeout;
    private int _resync;
    private int _disposed;

    public void Offer(in ClientEventFrame frame)
    {
        if (Volatile.Read(ref _resync) == 1)
        {
            return;
        }

        if (!_queue.Writer.TryWrite(frame))
        {
            Volatile.Write(ref _resync, 1);
            AppMetrics.ClientEventResyncs.Add(1);
        }
    }

    public void RequestResync() => Volatile.Write(ref _resync, 1);

    public bool TryRead(out ClientEventFrame frame)
    {
        if (_queue.Reader.TryRead(out frame))
        {
            return true;
        }

        if (Interlocked.Exchange(ref _resync, 0) == 1)
        {
            frame = Resync;
            return true;
        }

        return false;
    }

    public async ValueTask<ClientEventWait> WaitAsync(TimeSpan heartbeat, CancellationToken cancellationToken)
    {
        if (Volatile.Read(ref _disposed) == 1 || cancellationToken.IsCancellationRequested)
        {
            return ClientEventWait.Closed;
        }

        if (_queue.Reader.Count > 0 || Volatile.Read(ref _resync) == 1)
        {
            return ClientEventWait.Items;
        }

        var timeout = RentTimeout();
        timeout.CancelAfter(heartbeat);
        using var registration = cancellationToken.UnsafeRegister(static state => ((CancellationTokenSource)state!).Cancel(), timeout);
        try
        {
            var open = await _queue.Reader.WaitToReadAsync(timeout.Token);
            return open ? ClientEventWait.Items : ClientEventWait.Closed;
        }
        catch (OperationCanceledException)
        {
            return cancellationToken.IsCancellationRequested || Volatile.Read(ref _disposed) == 1
                ? ClientEventWait.Closed
                : Volatile.Read(ref _resync) == 1 ? ClientEventWait.Items : ClientEventWait.Heartbeat;
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1)
        {
            return;
        }

        owner.Unsubscribe(this);
        _queue.Writer.TryComplete();
        _timeout?.Dispose();
    }

    private CancellationTokenSource RentTimeout()
    {
        if (_timeout is not null && _timeout.TryReset())
        {
            return _timeout;
        }

        _timeout?.Dispose();
        _timeout = new CancellationTokenSource(Timeout.InfiniteTimeSpan, time);
        return _timeout;
    }
}

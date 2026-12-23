using System.Runtime.CompilerServices;
using Laneforge.App.Abstraction.Events;
using Laneforge.App.Events;

namespace Laneforge.Testing.Events;

internal sealed class ClientEventRecorder : IDisposable
{
    private static readonly ConditionalWeakTable<IClientEventStream, ClientEventRecorder> Recorders = new();

    private readonly IClientEventStream _stream;
    private readonly IClientEventSubscription _subscription;
    private readonly List<ClientEventFrame> _frames = [];

    private ClientEventRecorder(IClientEventStream stream)
    {
        _stream = stream;
        _subscription = stream.Subscribe(null);
    }

    public static ClientEventRecorder Start(IClientEventStream stream)
    {
        var recorder = new ClientEventRecorder(stream);
        Recorders.AddOrUpdate(stream, recorder);
        return recorder;
    }

    public static ClientEventRecorder For(IClientEventStream stream) =>
        Recorders.TryGetValue(stream, out var recorder)
            ? recorder
            : throw new InvalidOperationException("No recorder is attached to this client event stream; use AppHarness or ServerHarness.");

    public IReadOnlyList<ClientEventFrame> Frames
    {
        get
        {
            lock (_frames)
            {
                while (_subscription.TryRead(out var frame))
                {
                    _frames.Add(frame);
                }

                return [.. _frames];
            }
        }
    }

    public void Dispose()
    {
        Recorders.Remove(_stream);
        _subscription.Dispose();
    }
}

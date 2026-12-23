using System.Security.Cryptography;
using System.Text.Json;
using Laneforge.App.Abstraction.Events;
using Laneforge.App.Metrics;
using Laneforge.Common.Abstraction.Testing;
using Laneforge.Contracts.Events;

namespace Laneforge.App.Events;

[SingletonService(typeof(IClientEventStream), asSelf: true)]
internal sealed class ClientEventStream(IOptions<ClientEventOptions> options, TimeProvider time) : IClientEventStream, IClientEventPublisher, IResettableState
{
    private readonly Lock _lock = new();
    private readonly ClientEventRing _ring = new(options.Value.ReplayCapacity);
    private readonly int _subscriberCapacity = options.Value.SubscriberCapacity;
    private ClientEventSubscription[] _subscribers = [];
    private long _sequence;

    public string Epoch { get; } = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(4));

    public int SubscriberCount => Volatile.Read(ref _subscribers).Length;

    public ValueTask ResetAsync(CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _ring.Reset(_sequence + 1);
        }

        return ValueTask.CompletedTask;
    }

    public void Publish<TEvent>(TEvent clientEvent)
        where TEvent : IClientEvent
    {
        if (SubscriberCount == 0)
        {
            lock (_lock)
            {
                _sequence++;
                _ring.Reset(_sequence + 1);
            }

            AppMetrics.ClientEventsSkipped.Add(1);
            return;
        }

        var data = JsonSerializer.SerializeToUtf8Bytes(clientEvent, ClientEventTypeInfo<TEvent>.Value);
        lock (_lock)
        {
            var sequence = ++_sequence;
            var frame = new ClientEventFrame(ClientEventId.Format(Epoch, sequence), clientEvent.Type, data);
            _ring.Add(sequence, frame);
            var subscribers = _subscribers;
            for (var i = 0; i < subscribers.Length; i++)
            {
                subscribers[i].Offer(frame);
            }
        }

        AppMetrics.ClientEventsPublished.Add(1);
    }

    public IClientEventSubscription Subscribe(string? lastEventId)
    {
        var subscription = new ClientEventSubscription(this, _subscriberCapacity, time);
        lock (_lock)
        {
            if (lastEventId is not null)
            {
                var replayed = ClientEventId.TryParse(lastEventId, Epoch, out var sequence)
                               && sequence <= _sequence
                               && _ring.TryReplayAfter(sequence, subscription);
                if (!replayed)
                {
                    subscription.RequestResync();
                }
            }

            _subscribers = [.. _subscribers, subscription];
        }

        AppMetrics.ClientEventSubscribers.Add(1);
        return subscription;
    }

    internal void Unsubscribe(ClientEventSubscription subscription)
    {
        lock (_lock)
        {
            var index = Array.IndexOf(_subscribers, subscription);
            if (index < 0)
            {
                return;
            }

            var remaining = new ClientEventSubscription[_subscribers.Length - 1];
            Array.Copy(_subscribers, 0, remaining, 0, index);
            Array.Copy(_subscribers, index + 1, remaining, index, _subscribers.Length - index - 1);
            Volatile.Write(ref _subscribers, remaining);
        }

        AppMetrics.ClientEventSubscribers.Add(-1);
    }
}

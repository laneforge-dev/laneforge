namespace Laneforge.Core.Abstraction.Events;

[RegisterImplementations(RegistrationLifetime.Scoped)]
internal interface IEventHandler<in TEvent>
    where TEvent : IEvent
{
    ValueTask HandleAsync(TEvent @event, CancellationToken cancellationToken);
}

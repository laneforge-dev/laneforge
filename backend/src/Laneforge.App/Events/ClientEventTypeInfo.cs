using System.Text.Json.Serialization.Metadata;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Json;

namespace Laneforge.App.Events;

internal static class ClientEventTypeInfo<TEvent>
    where TEvent : IClientEvent
{
    public static readonly JsonTypeInfo<TEvent> Value =
        ContractsJsonContext.Default.GetTypeInfo(typeof(TEvent)) as JsonTypeInfo<TEvent>
        ?? throw new InvalidOperationException($"{typeof(TEvent).Name} is missing in ContractsJsonContext.");
}

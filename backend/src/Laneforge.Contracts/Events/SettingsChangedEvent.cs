using System.Text.Json.Serialization;

namespace Laneforge.Contracts.Events;

public sealed record SettingsChangedEvent(string Group) : ICoalescingClientEvent
{
    [JsonIgnore]
    public string Type => ClientEventTypes.SettingsChanged;

    [JsonIgnore]
    public string CoalescingKey => Group;
}

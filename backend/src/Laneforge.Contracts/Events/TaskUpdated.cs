using System.Globalization;
using System.Text.Json.Serialization;
using Laneforge.Contracts.Tasks.Models;

namespace Laneforge.Contracts.Events;

public sealed record TaskUpdated(TaskContract Task) : ICoalescingClientEvent
{
    [JsonIgnore]
    public string Type => ClientEventTypes.TaskUpdated;

    [JsonIgnore]
    public string CoalescingKey => Task.Id.ToString("N", CultureInfo.InvariantCulture);
}

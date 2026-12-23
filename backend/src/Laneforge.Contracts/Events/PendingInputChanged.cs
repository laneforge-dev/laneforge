using System.Text.Json.Serialization;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.Contracts.Events;

public sealed record PendingInputChanged(Guid LaneId, PendingInputContract Input) : IClientEvent
{
    [JsonIgnore]
    public string Type => ClientEventTypes.PendingInputUpdated;
}

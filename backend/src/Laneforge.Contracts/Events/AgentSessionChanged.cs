using System.Globalization;
using System.Text.Json.Serialization;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.Contracts.Events;

public sealed record AgentSessionChanged(Guid SessionId, AgentSessionContract Session) : ICoalescingClientEvent
{
    [JsonIgnore]
    public string Type => ClientEventTypes.AgentUpdated;

    [JsonIgnore]
    public string CoalescingKey => SessionId.ToString("N", CultureInfo.InvariantCulture);
}

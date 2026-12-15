using System.Text.Json.Serialization;

namespace Laneforge.Contracts.Events;

public sealed record RepositoryRemoved(Guid RepositoryId) : IClientEvent
{
    [JsonIgnore]
    public string Type => ClientEventTypes.RepositoryRemoved;
}

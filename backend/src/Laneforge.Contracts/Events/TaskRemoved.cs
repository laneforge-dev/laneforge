using System.Text.Json.Serialization;

namespace Laneforge.Contracts.Events;

public sealed record TaskRemoved(Guid TaskId, Guid RepositoryId) : IClientEvent
{
    [JsonIgnore]
    public string Type => ClientEventTypes.TaskRemoved;
}

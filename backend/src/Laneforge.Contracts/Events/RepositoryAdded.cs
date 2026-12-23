using System.Text.Json.Serialization;
using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.Contracts.Events;

public sealed record RepositoryAdded(RepositoryContract Repository) : IClientEvent
{
    [JsonIgnore]
    public string Type => ClientEventTypes.RepositoryAdded;
}

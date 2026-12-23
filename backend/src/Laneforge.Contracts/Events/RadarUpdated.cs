using System.Text.Json.Serialization;
using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.Contracts.Events;

public sealed record RadarUpdated(Guid RepositoryId, RadarSnapshotContract Snapshot) : IClientEvent
{
    [JsonIgnore]
    public string Type => ClientEventTypes.RadarUpdated;
}

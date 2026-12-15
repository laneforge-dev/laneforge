using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Radar.Get;

public sealed record GetRadarQuery(Guid RepositoryId) : IQuery<RadarSnapshotContract>;

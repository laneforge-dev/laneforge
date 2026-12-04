namespace Laneforge.Host.Features.Radar.Endpoints.GetRadar;

internal sealed record GetRadarQuery(Guid RepositoryId) : IQuery<RadarSnapshotContract>;

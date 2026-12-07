namespace Laneforge.Host.Features.Radar.Events;

internal sealed record RadarUpdated(RadarSnapshotContract Snapshot) : IEvent;

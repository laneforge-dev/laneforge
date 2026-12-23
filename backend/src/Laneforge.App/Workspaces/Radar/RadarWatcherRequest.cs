namespace Laneforge.App.Workspaces.Radar;

internal sealed class RadarWatcherRequest(RadarSignals signals, Guid repositoryId)
{
    public void Fire() => signals.Request(repositoryId);
}

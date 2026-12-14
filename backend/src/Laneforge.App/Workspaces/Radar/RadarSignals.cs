using System.Collections.Concurrent;

namespace Laneforge.App.Workspaces.Radar;

[SingletonService]
internal sealed class RadarSignals
{
    private readonly ConcurrentQueue<Guid> _bumpedLanes = new();
    private readonly ConcurrentQueue<Guid> _requestedRepositories = new();

    public IReadOnlyCollection<Guid> BumpedLanes => _bumpedLanes;

    public IReadOnlyCollection<Guid> RequestedRepositories => _requestedRepositories;

    public void Bump(Guid laneId) => _bumpedLanes.Enqueue(laneId);

    public void Request(Guid repositoryId) => _requestedRepositories.Enqueue(repositoryId);
}

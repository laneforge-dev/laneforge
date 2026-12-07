using System.Collections.Concurrent;
using Laneforge.Host.Features.Radar.Models;

namespace Laneforge.Host.Features.Radar.Services;

[SingletonService]
internal sealed class RadarSnapshotCache
{
    public ConcurrentDictionary<Guid, RadarCacheEntry> Entries { get; } = new();
}

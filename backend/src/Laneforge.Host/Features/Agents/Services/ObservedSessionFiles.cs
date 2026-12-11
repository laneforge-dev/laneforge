using Laneforge.Host.Features.Agents.Models;

namespace Laneforge.Host.Features.Agents.Services;

[SingletonService]
internal sealed class ObservedSessionFiles
{
    public Dictionary<string, ObservedFileState> States { get; } = new(StringComparer.Ordinal);

    public SemaphoreSlim ScanLock { get; } = new(1, 1);

    public bool Discovering { get; set; }
}

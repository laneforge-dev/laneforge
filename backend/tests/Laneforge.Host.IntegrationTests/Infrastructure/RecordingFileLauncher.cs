using System.Collections.Concurrent;
using Laneforge.Core.Abstraction.Media;

namespace Laneforge.Host.IntegrationTests.Infrastructure;

internal sealed class RecordingFileLauncher : IFileLauncher
{
    private readonly ConcurrentQueue<string> _launches = new();

    public IReadOnlyList<string> Launches => [.. _launches];

    public Task OpenAsync(string path, CancellationToken cancellationToken)
    {
        _launches.Enqueue($"open {path}");
        return Task.CompletedTask;
    }

    public Task RevealAsync(string path, CancellationToken cancellationToken)
    {
        _launches.Enqueue($"reveal {path}");
        return Task.CompletedTask;
    }
}

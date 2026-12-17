using Laneforge.App.Abstraction.Media;

namespace Laneforge.App.IntegrationTests.Fakes;

internal sealed class RecordingFileLauncher : IFileLauncher
{
    private readonly List<string> _opened = [];
    private readonly List<string> _revealed = [];

    public IReadOnlyList<string> Opened => _opened;

    public IReadOnlyList<string> Revealed => _revealed;

    public Task OpenAsync(string path, CancellationToken cancellationToken)
    {
        _opened.Add(path);
        return Task.CompletedTask;
    }

    public Task RevealAsync(string path, CancellationToken cancellationToken)
    {
        _revealed.Add(path);
        return Task.CompletedTask;
    }
}

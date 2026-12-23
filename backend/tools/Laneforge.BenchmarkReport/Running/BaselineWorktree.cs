using Laneforge.BenchmarkReport.Abstraction.Running;

namespace Laneforge.BenchmarkReport.Running;

internal sealed class BaselineWorktree(ICommandRunner runner, string repositoryRoot, string path) : IAsyncDisposable
{
    public string Path { get; } = path;

    public async ValueTask DisposeAsync() =>
        await runner.CaptureAsync("git", ["worktree", "remove", "--force", Path], repositoryRoot, CancellationToken.None);
}

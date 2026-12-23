using Laneforge.BenchmarkReport.Abstraction.Running;

namespace Laneforge.BenchmarkReport.Running;

[SingletonService]
internal sealed class BaselineWorktrees(ICommandRunner runner)
{
    public async Task<BaselineWorktree> CreateAsync(string repositoryRoot, string reference, CancellationToken cancellationToken)
    {
        var path = Path.Combine(Path.GetTempPath(), "laneforge-bench-baseline-" + Guid.NewGuid().ToString("N"));
        await runner.CaptureAsync("git", ["worktree", "add", "--detach", path, reference], repositoryRoot, cancellationToken);
        return new BaselineWorktree(runner, repositoryRoot, path);
    }
}

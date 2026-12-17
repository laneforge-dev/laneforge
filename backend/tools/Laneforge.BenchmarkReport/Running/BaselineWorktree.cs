namespace Laneforge.BenchmarkReport.Running;

internal sealed class BaselineWorktree : IAsyncDisposable
{
    private readonly string _repositoryRoot;

    private BaselineWorktree(string repositoryRoot, string path, string reference)
    {
        _repositoryRoot = repositoryRoot;
        Path = path;
        Reference = reference;
    }

    public string Path { get; }

    public string Reference { get; }

    public static async Task<BaselineWorktree> CreateAsync(string repositoryRoot, string reference, CancellationToken cancellationToken)
    {
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "laneforge-bench-baseline-" + Guid.NewGuid().ToString("N"));
        await CommandRunner.CaptureAsync("git", ["worktree", "add", "--detach", path, reference], repositoryRoot, cancellationToken);
        return new BaselineWorktree(repositoryRoot, path, reference);
    }

    public async ValueTask DisposeAsync() =>
        await CommandRunner.CaptureAsync("git", ["worktree", "remove", "--force", Path], _repositoryRoot, CancellationToken.None);
}

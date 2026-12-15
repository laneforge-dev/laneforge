using Laneforge.App.Costs.Yield;
using Laneforge.App.IntegrationTests.Costs.Support;
using Laneforge.Contracts.Costs.Models;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Testing.Git;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Costs;

public sealed class LaneYieldReaderTests : IAsyncLifetime
{
    private readonly AppHarness _harness = AppHarness.Create().WithRealGit().Build();
    private readonly GitTestRepository _repository = GitTestRepository.Create();
    private readonly Guid _repositoryId = Guid.NewGuid();

    public ValueTask InitializeAsync() => _harness.InitializeAsync();

    public async ValueTask DisposeAsync()
    {
        await _harness.DisposeAsync();
        _repository.Dispose();
    }

    [Fact]
    public async Task Merged_lane_is_productive()
    {
        var fork = Branch("lane-p", 1).Fork;
        Merge("lane-p");

        (await ClassifyAsync(Lane("lane-p", fork, merged: true))).Should().Be(LaneYieldContract.Productive);
    }

    [Fact]
    public async Task Merged_then_reverted_lane_is_reverted()
    {
        var fork = Branch("lane-r", 1).Fork;
        Merge("lane-r");
        _repository.Git(null, "revert", "--no-edit", "HEAD");

        (await ClassifyAsync(Lane("lane-r", fork, merged: true))).Should().Be(LaneYieldContract.Reverted);
    }

    [Fact]
    public async Task Removed_unmerged_lane_is_abandoned()
    {
        var commits = Branch("lane-a", 2);
        _repository.Git(null, "branch", "-D", "lane-a");

        (await ClassifyAsync(Lane("lane-a", commits.Fork, lastHead: commits.Head, deleted: true))).Should().Be(LaneYieldContract.Abandoned);
    }

    [Fact]
    public async Task Merged_lane_with_later_commits_is_productive()
    {
        var fork = Branch("lane-m", 1).Fork;
        Merge("lane-m");
        _repository.Checkout("lane-m");
        _repository.WriteFile("later.txt", "later\n").CommitAll("later");
        _repository.Checkout("main");

        (await ClassifyAsync(Lane("lane-m", fork, merged: true))).Should().Be(LaneYieldContract.Productive);
    }

    [Fact]
    public async Task Open_unmerged_lane_is_ambiguous()
    {
        var fork = Branch("lane-u", 1).Fork;

        (await ClassifyAsync(Lane("lane-u", fork))).Should().Be(LaneYieldContract.Ambiguous);
    }

    [Fact]
    public async Task Missing_fork_is_read_from_git()
    {
        Branch("lane-f", 1);
        Merge("lane-f");

        (await ClassifyAsync(Lane("lane-f", null, merged: true))).Should().Be(LaneYieldContract.Productive);
    }

    [Fact]
    public async Task Unknown_repository_is_ambiguous()
    {
        var lane = Lane("lane-x", "abc") with { RepositoryPath = Path.Combine(_repository.RootPath, "missing") };

        (await ClassifyAsync(lane)).Should().Be(LaneYieldContract.Ambiguous);
    }

    private LaneCommits Branch(string name, int commits)
    {
        var fork = _repository.Head();
        _repository.Git(null, "checkout", "--quiet", "-b", name);
        for (var index = 0; index < commits; index++)
        {
            _repository.WriteFile($"{name}-{index}.txt", $"{index}\n").CommitAll($"{name} {index}");
        }

        var head = _repository.Head();
        _repository.Checkout("main");
        return new LaneCommits(fork, head);
    }

    private void Merge(string branch) => _repository.Git(null, "merge", "--quiet", "--ff-only", branch);

    private CostLane Lane(string branch, string? fork, string? lastHead = null, bool merged = false, bool deleted = false) =>
        new(Guid.NewGuid(), _repositoryId, _repository.Path, "main", LaneKind.Branch, branch, fork, lastHead, merged ? DateTimeOffset.UnixEpoch : null, deleted);

    private async Task<LaneYieldContract> ClassifyAsync(CostLane lane)
    {
        await using var scope = _harness.Services.CreateAsyncScope();
        var yields = await scope.ServiceProvider.GetRequiredService<LaneYieldReader>().ReadAsync([lane], TestContext.Current.CancellationToken);
        return yields[lane.LaneId];
    }
}

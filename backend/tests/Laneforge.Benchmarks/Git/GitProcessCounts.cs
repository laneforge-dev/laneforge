using System.Globalization;
using Laneforge.Git.Models.History;
using Laneforge.Git.Models.Overlaps;
using Laneforge.Git.Models.Status;
using Laneforge.Testing.Git;

namespace Laneforge.Benchmarks.Git;

internal static class GitProcessCounts
{
    public const string Argument = "--git-process-counts";

    public static async Task RunAsync()
    {
        using var repository = GitTestRepository.Create();
        var baseCommit = repository.Head();
        List<string> worktrees = [];
        for (var lane = 0; lane < 30; lane++)
        {
            repository.CreateBranch($"lane-{lane}");
        }

        for (var lane = 0; lane < 5; lane++)
        {
            var path = repository.AddWorktree($"wt-{lane}", $"wt-{lane}");
            repository.WriteFile($"lane-{lane}.txt", "x\n", path).CommitAll($"Lane {lane}", path);
            repository.WriteFile($"dirty-{lane}.txt", "x\n", path);
            worktrees.Add(path);
        }

        using var harness = new GitHarness();
        var git = harness.Git.In(repository.Path);
        await Measure(harness, "LocateAsync", () => harness.Git.LocateAsync(repository.Path, null, CancellationToken.None));
        await Measure(harness, "SummaryAsync", () => git.SummaryAsync(CancellationToken.None));
        await Measure(harness, "StatusAsync (base + subjects + origin)", () => harness.Git.In(worktrees[0]).StatusAsync(new GitStatusOptions("main"), CancellationToken.None));
        await Measure(harness, "ReadLaneAsync committed only", () => harness.Radar.ReadLaneAsync(
            new RadarLaneQuery("k", "wt-0", repository.Path, baseCommit, repository.Head(worktrees[0]), null), CancellationToken.None));
        await Measure(harness, "ReadLaneAsync with worktree", () => harness.Radar.ReadLaneAsync(
            new RadarLaneQuery("k", "wt-0", repository.Path, baseCommit, repository.Head(worktrees[0]), worktrees[0]), CancellationToken.None));
        harness.Processes.Reset();
        foreach (var worktree in worktrees)
        {
            await harness.Radar.ReadLaneAsync(new RadarLaneQuery(worktree, worktree, repository.Path, baseCommit, repository.Head(worktree), worktree), CancellationToken.None);
        }

        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"| Radar refresh, 5 worktree lanes (30 branches) | {harness.Processes.Count} |"));
    }

    private static async Task Measure<T>(GitHarness harness, string name, Func<Task<T>> action)
    {
        await action();
        harness.Processes.Reset();
        await action();
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"| {name} | {harness.Processes.Count} | {string.Join(", ", harness.Processes.Started)} |"));
    }
}

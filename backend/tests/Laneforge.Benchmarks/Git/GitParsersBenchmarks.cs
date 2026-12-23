using BenchmarkDotNet.Attributes;
using Laneforge.Git.Abstraction.Parsing;
using Laneforge.Git.Models.Repositories;
using Laneforge.Git.Parsing;
using Laneforge.Testing.Git;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.Git;

[Scenario(
    "Git parsers",
    "DiffParser / StatusParser / LogParser / WorktreeListParser / ForEachRefParser over UTF-8 spans",
    84,
    "69/84-g-git-module",
    "raw git output of one repository with 300 files, 200 commits, 30 branches and 5 worktrees (`git/*.out`, written by the generator with fixed dates); each side parses the output of the git command it runs")]
public class GitParsersBenchmarks : BenchmarkBase
{
    private GitHarness _harness = null!;
    private DiffParser _diff = null!;
    private StatusParser _status = null!;
    private LogParser _log = null!;
    private WorktreeListParser _worktrees = null!;
    private ForEachRefParser _refs = null!;
    private byte[] _diffOutput = [];
    private byte[] _statusOutput = [];
    private byte[] _logOutput = [];
    private byte[] _worktreeOutput = [];
    private byte[] _refOutput = [];

    [GlobalSetup]
    public void Setup()
    {
        _harness = new GitHarness();
        var parsers = _harness.Services.GetRequiredService<IGitParserFactory>();
        _diff = parsers.Get<DiffParser>();
        _status = parsers.Get<StatusParser>();
        _log = parsers.Get<LogParser>();
        _worktrees = parsers.Get<WorktreeListParser>();
        _refs = parsers.Get<ForEachRefParser>();
        _diffOutput = BenchmarkFixtures.Bytes("git/diff.out");
        _statusOutput = BenchmarkFixtures.Bytes("git/status-v2.out");
        _logOutput = BenchmarkFixtures.Bytes("git/log.out");
        _worktreeOutput = BenchmarkFixtures.Bytes("git/worktree-list.out");
        _refOutput = BenchmarkFixtures.Bytes("git/for-each-ref.out");
    }

    [GlobalCleanup]
    public void Cleanup() => _harness.Dispose();

    [Benchmark]
    public int Diff() => _diff.Parse(_diffOutput, GitParseContext.Success).Count;

    [Benchmark]
    public int Status() => _status.Parse(_statusOutput, GitParseContext.Success).Files.Count;

    [Benchmark]
    public int Log() => _log.Parse(_logOutput, GitParseContext.Success).Count;

    [Benchmark]
    public int WorktreeList() => _worktrees.Parse(_worktreeOutput, GitParseContext.Success).Count;

    [Benchmark]
    public int ForEachRef() => _refs.Parse(_refOutput, GitParseContext.Success).Branches.Count;
}

using System.Text;
using BenchmarkDotNet.Attributes;
using Laneforge.Git.Abstraction.Parsing;
using Laneforge.Git.Models.Repositories;
using Laneforge.Git.Parsing;
using Laneforge.Testing.Git;
using Microsoft.Extensions.DependencyInjection;
using Old = Laneforge.Benchmarks.Git.Baseline;

namespace Laneforge.Benchmarks.Git;

public class GitParserBenchmarks : BenchmarkBase
{
    private GitParserFixture _fixture = null!;
    private GitHarness _harness = null!;
    private DiffParser _diff = null!;
    private StatusParser _status = null!;
    private LogParser _log = null!;
    private WorktreeListParser _worktrees = null!;
    private ForEachRefParser _refs = null!;

    [GlobalSetup]
    public void Setup()
    {
        _fixture = new GitParserFixture();
        _harness = new GitHarness();
        var parsers = _harness.Services.GetRequiredService<IGitParserFactory>();
        _diff = parsers.Get<DiffParser>();
        _status = parsers.Get<StatusParser>();
        _log = parsers.Get<LogParser>();
        _worktrees = parsers.Get<WorktreeListParser>();
        _refs = parsers.Get<ForEachRefParser>();
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _harness.Dispose();
        _fixture.Dispose();
    }

    [Benchmark]
    [BenchmarkCategory("Diff")]
    public int DiffBaseline() => Old.GitDiffParser.Parse(Encoding.UTF8.GetString(_fixture.Diff)).Count;

    [Benchmark]
    [BenchmarkCategory("Diff")]
    public int DiffSpan() => _diff.Parse(_fixture.Diff, GitParseContext.Success).Count;

    [Benchmark]
    [BenchmarkCategory("Status")]
    public int StatusBaseline() => Old.GitOutputParser.ParsePorcelainStatus(Encoding.UTF8.GetString(_fixture.StatusV1)).Count;

    [Benchmark]
    [BenchmarkCategory("Status")]
    public int StatusSpan() => _status.Parse(_fixture.StatusV2, GitParseContext.Success).Files.Count;

    [Benchmark]
    [BenchmarkCategory("Log")]
    public int LogBaseline() =>
        Old.GitHistoryParser.ParseCommitHeaders(Encoding.UTF8.GetString(_fixture.LogHeaders)).Count
        + Old.GitOutputParser.ParseNameStatus(Encoding.UTF8.GetString(_fixture.LogNameStatus)).Count;

    [Benchmark]
    [BenchmarkCategory("Log")]
    public int LogSpan() => _log.Parse(_fixture.Log, GitParseContext.Success).Count;

    [Benchmark]
    [BenchmarkCategory("WorktreeList")]
    public int WorktreeListBaseline() => Old.GitOutputParser.ParseWorktrees(Encoding.UTF8.GetString(_fixture.WorktreeList)).Count;

    [Benchmark]
    [BenchmarkCategory("WorktreeList")]
    public int WorktreeListSpan() => _worktrees.Parse(_fixture.WorktreeList, GitParseContext.Success).Count;

    [Benchmark]
    [BenchmarkCategory("ForEachRef")]
    public int ForEachRefBaseline() => Old.GitOutputParser.ParseBranches(Encoding.UTF8.GetString(_fixture.ForEachRefBaseline)).Count;

    [Benchmark]
    [BenchmarkCategory("ForEachRef")]
    public int ForEachRefSpan() => _refs.Parse(_fixture.ForEachRef, GitParseContext.Success).Branches.Count;
}

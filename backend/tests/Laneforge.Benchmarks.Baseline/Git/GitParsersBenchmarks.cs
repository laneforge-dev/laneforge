using System.Text;
using BenchmarkDotNet.Attributes;
using Laneforge.Core.Git;

namespace Laneforge.Benchmarks.Baseline.Git;

[Scenario("GitDiffParser.Parse / GitOutputParser / GitHistoryParser over decoded strings")]
public class GitParsersBenchmarks : BenchmarkBase
{
    private byte[] _diff = [];
    private byte[] _status = [];
    private byte[] _logHeaders = [];
    private byte[] _logNameStatus = [];
    private byte[] _worktrees = [];
    private byte[] _refs = [];

    [GlobalSetup]
    public void Setup()
    {
        _diff = BenchmarkFixtures.Bytes("git/diff.out");
        _status = BenchmarkFixtures.Bytes("git/status-v1.out");
        _logHeaders = BenchmarkFixtures.Bytes("git/log-headers.out");
        _logNameStatus = BenchmarkFixtures.Bytes("git/log-name-status.out");
        _worktrees = BenchmarkFixtures.Bytes("git/worktree-list.out");
        _refs = BenchmarkFixtures.Bytes("git/for-each-ref-names.out");
    }

    [Benchmark]
    public int Diff() => GitDiffParser.Parse(Encoding.UTF8.GetString(_diff)).Count;

    [Benchmark]
    public int Status() => GitOutputParser.ParsePorcelainStatus(Encoding.UTF8.GetString(_status)).Count;

    [Benchmark]
    public int Log() =>
        GitHistoryParser.ParseCommitHeaders(Encoding.UTF8.GetString(_logHeaders)).Count
        + GitOutputParser.ParseNameStatus(Encoding.UTF8.GetString(_logNameStatus)).Count;

    [Benchmark]
    public int WorktreeList() => GitOutputParser.ParseWorktrees(Encoding.UTF8.GetString(_worktrees)).Count;

    [Benchmark]
    public int ForEachRef() => GitOutputParser.ParseBranches(Encoding.UTF8.GetString(_refs)).Count;
}

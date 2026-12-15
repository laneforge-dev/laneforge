using BenchmarkDotNet.Attributes;
using Laneforge.Core.Abstraction.Agents;
using Laneforge.Core.Agents.Observed;
using Laneforge.Core.Agents.Observed.Options;
using Microsoft.Extensions.Options;

namespace Laneforge.Benchmarks.Baseline.Agents;

[Scenario("ObservedLogReader.ReadCompleteLinesAsync + ObservedSessionSourceBase.Parse")]
public class AgentsObservedReadBenchmarks : BenchmarkBase
{
    private ClaudeCodeObservedSource _claude = null!;
    private CodexObservedSource _codex = null!;
    private string _claudePath = "";
    private string _codexPath = "";

    [GlobalSetup]
    public void Setup()
    {
        _claudePath = BenchmarkFixtures.PathOf("observed/claude-20mb.jsonl");
        _codexPath = BenchmarkFixtures.PathOf("observed/codex-20mb.jsonl");
        var options = Options.Create(new ObservedSessionsOptions());
        _claude = new ClaudeCodeObservedSource(options);
        _codex = new CodexObservedSource(options);
    }

    [Benchmark]
    public Task<int> ClaudeFullRead() => ReadAllAsync(_claude, _claudePath);

    [Benchmark]
    public Task<int> CodexFullRead() => ReadAllAsync(_codex, _codexPath);

    private static async Task<int> ReadAllAsync(IObservedSessionSource source, string path)
    {
        long offset = 0;
        string? boundary = null;
        var count = 0;
        while (true)
        {
            var lines = await ObservedLogReader.ReadCompleteLinesAsync(path, offset, boundary, CancellationToken.None);
            count += source.Parse(lines.Lines).Events.Count;
            offset = lines.NextOffset;
            boundary = lines.BoundaryHash;
            if (!lines.HasMore)
            {
                return count;
            }
        }
    }
}

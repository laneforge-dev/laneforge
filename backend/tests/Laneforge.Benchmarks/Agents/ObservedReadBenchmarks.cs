using BenchmarkDotNet.Attributes;
using Laneforge.Agents.Abstraction.Parts;
using Laneforge.Agents.Claude.Observed;
using Laneforge.Agents.Codex.Observed;
using Laneforge.Agents.Common.Observed;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Observed;
using Laneforge.Common.Memory;
using Microsoft.Extensions.Options;

namespace Laneforge.Benchmarks.Agents;

public class ObservedReadBenchmarks : BenchmarkBase
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "laneforge-benchmarks", Guid.NewGuid().ToString("N"));
    private ClaudeObservedSessions _claude = null!;
    private CodexObservedSessions _codex = null!;
    private ObservedSource _claudeSource = null!;
    private ObservedSource _codexSource = null!;

    [GlobalSetup]
    public void Setup()
    {
        Directory.CreateDirectory(_directory);
        _claudeSource = ObservedLogFiles.Describe(AgentBenchmarkData.WriteClaudeTranscript(_directory))!;
        _codexSource = ObservedLogFiles.Describe(AgentBenchmarkData.WriteCodexRollout(_directory))!;
        var options = Options.Create(new ObservedOptions());
        var files = new ObservedLogFiles(new BufferPool(), options);
        _claude = new ClaudeObservedSessions(files, new ObservedCatalog(files, options));
        _codex = new CodexObservedSessions(files, new ObservedCatalog(files, options));
    }

    [GlobalCleanup]
    public void Cleanup() => Directory.Delete(_directory, true);

    [Benchmark]
    public Task<int> ClaudeFullRead() => ReadAllAsync(_claude, _claudeSource);

    [Benchmark]
    public Task<int> CodexFullRead() => ReadAllAsync(_codex, _codexSource);

    private static async Task<int> ReadAllAsync(IAgentObservedSessions sessions, ObservedSource source)
    {
        ObservedCursor? cursor = null;
        var count = 0;
        while (true)
        {
            var chunk = await sessions.ReadAsync(source, cursor, AgentSettings.Default, CancellationToken.None);
            count += chunk.Events.Count;
            cursor = chunk.Next;
            if (!chunk.HasMore)
            {
                return count;
            }
        }
    }
}

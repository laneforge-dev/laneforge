using BenchmarkDotNet.Attributes;
using Laneforge.Agents.Abstraction.Parts;
using Laneforge.Agents.Claude;
using Laneforge.Agents.Claude.Observed;
using Laneforge.Agents.Codex;
using Laneforge.Agents.Codex.Observed;
using Laneforge.Agents.Common.Observed;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Observed;
using Laneforge.Common.Memory;
using Laneforge.Testing.Environment;
using Microsoft.Extensions.Options;

namespace Laneforge.Benchmarks.Agents;

[Scenario(
    "Agents observed read",
    "ObservedLogFiles behind ClaudeObservedSessions / CodexObservedSessions.ReadAsync",
    85,
    "69/85-a-agents-module",
    "one full read from offset 0 until `HasMore` is false of `observed/claude-20mb.jsonl` and `observed/codex-20mb.jsonl` (20 MiB each, 20 KB tool output per step)")]
public class AgentsObservedReadBenchmarks : BenchmarkBase
{
    private ClaudeObservedSessions _claude = null!;
    private CodexObservedSessions _codex = null!;
    private ObservedSource _claudeSource = null!;
    private ObservedSource _codexSource = null!;

    [GlobalSetup]
    public void Setup()
    {
        _claudeSource = ObservedLogFiles.Describe(BenchmarkFixtures.PathOf("observed/claude-20mb.jsonl"))!;
        _codexSource = ObservedLogFiles.Describe(BenchmarkFixtures.PathOf("observed/codex-20mb.jsonl"))!;
        var options = Options.Create(new ObservedOptions());
        var files = new ObservedLogFiles(new BufferPool(), options);
        var environment = new TestUserEnvironment(Path.GetDirectoryName(BenchmarkFixtures.PathOf("observed/claude-20mb.jsonl"))!);
        _claude = new ClaudeObservedSessions(new ClaudeLocations(environment), files, new ObservedCatalog(files, options));
        _codex = new CodexObservedSessions(new CodexLocations(environment), files, new ObservedCatalog(files, options));
    }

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

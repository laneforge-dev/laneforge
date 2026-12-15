using System.Reflection;
using BenchmarkDotNet.Attributes;
using Laneforge.Benchmarks.Baseline.Server;
using Laneforge.Core.Agents.Models;
using Laneforge.Core.Store.Models;
using Laneforge.Host.Features.Agents.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.Baseline.App;

[Scenario("AgentSessionManager.ApplyEventAsync, one scope and one commit per event (AgentSessionScopes.PumpAsync)")]
public class AgentEventApplierBenchmarks : BenchmarkBase
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly MethodInfo ApplyEvent =
        typeof(AgentSessionManager).GetMethod("ApplyEventAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;

    private OldHost _host = null!;
    private AgentSessionScopes _scopes = null!;
    private Guid _sessionId;
    private AgentEvent[] _events = [];

    [Params(1, 16, 64)]
    public int Events { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _host = OldHost.Start();
        _scopes = _host.Services.GetRequiredService<AgentSessionScopes>();
        var repository = _host.AddRepository(Path.Combine(_host.RootPath, "repo"));
        _sessionId = Guid.NewGuid();
        _host.Commit(database => database.AgentSessions.Add(new AgentSession(
            _sessionId,
            AgentSessionKind.Managed,
            AgentVendor.ClaudeCode,
            repository.Id,
            null,
            "ext-applier",
            repository.Path,
            null,
            AgentSessionStatus.Running,
            null,
            null,
            Now,
            Now)));
        _events = [.. Enumerable.Range(0, Events).Select(index => new AgentEvent(AgentEventKind.Text, Text: $"Line {index} of the agent answer."))];
    }

    [GlobalCleanup]
    public void Cleanup() => _host.Dispose();

    [Benchmark]
    public async Task ApplyBatch()
    {
        foreach (var agentEvent in _events)
        {
            await _scopes.RunAsync(manager => (Task)ApplyEvent.Invoke(manager, [_sessionId, agentEvent])!);
        }
    }
}

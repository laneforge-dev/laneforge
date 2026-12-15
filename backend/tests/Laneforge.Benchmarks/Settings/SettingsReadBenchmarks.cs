using BenchmarkDotNet.Attributes;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Settings.Get;
using Laneforge.App.Settings.Update;
using Laneforge.Benchmarks.App;
using Laneforge.Contracts.Settings.Models;
using Laneforge.Testing.Agents;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.Settings;

[Scenario(
    "Settings read",
    "GetSettingsQuery -> GetSettingsHandler -> SettingsMapping.ToContractAsync",
    89,
    "69/89-e-settings-attachments",
    "GetSettings with stored `general` and `agents` groups, 2 known agents, preferred agent set")]
public class SettingsReadBenchmarks : BenchmarkBase
{
    private SessionBenchmarkWorld _world = null!;

    [GlobalSetup]
    public void Setup()
    {
        var first = FakeAgent.Exclusive("bench-first");
        var second = FakeAgent.Shared("bench-second");
        _world = SessionBenchmarkWorld.Create(first, second);
        using var scope = _world.Harness.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<IMediator>()
            .Send(
                new UpdateSettingsCommand(
                    AgentModes.AcceptEdits,
                    second.Descriptor.Id.Value,
                    true,
                    true,
                    null,
                    true,
                    [new AgentPathContract(first.Descriptor.Id.Value, Environment.ProcessPath), new AgentPathContract(second.Descriptor.Id.Value, null)]),
                CancellationToken.None)
            .AsTask()
            .GetAwaiter()
            .GetResult();
    }

    [GlobalCleanup]
    public void Cleanup() => _world.Dispose();

    [Benchmark]
    public async Task<SettingsContract> GetSettings()
    {
        await using var scope = _world.Harness.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IMediator>().Send(new GetSettingsQuery(), CancellationToken.None);
    }
}

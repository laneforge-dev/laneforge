using BenchmarkDotNet.Attributes;
using Laneforge.Benchmarks.Baseline.Server;
using Laneforge.Contracts.Features.Agents.Models;
using Laneforge.Contracts.Features.Settings.Models;
using Laneforge.Host.Features.Settings.Endpoints.GetSettings;
using Laneforge.Host.Features.Settings.Endpoints.UpdateSettings;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.Baseline.Settings;

[Scenario("GetSettingsQueryHandler (via IMediator) -> SettingsService.GetAsync, settings rows in SQLite")]
public class SettingsReadBenchmarks : BenchmarkBase
{
    private OldHost _host = null!;

    [GlobalSetup]
    public void Setup()
    {
        _host = OldHost.Start();
        _host.InScopeAsync(services => services.GetRequiredService<IMediator>()
                .Send(new UpdateSettingsCommand("acceptEdits", Environment.ProcessPath, null, AgentVendorContract.Codex, true, true, null, true), CancellationToken.None)
                .AsTask())
            .GetAwaiter()
            .GetResult();
    }

    [GlobalCleanup]
    public void Cleanup() => _host.Dispose();

    [Benchmark]
    public Task<SettingsContract> GetSettings() =>
        _host.InScopeAsync(services => services.GetRequiredService<IMediator>().Send(new GetSettingsQuery(), CancellationToken.None).AsTask());
}

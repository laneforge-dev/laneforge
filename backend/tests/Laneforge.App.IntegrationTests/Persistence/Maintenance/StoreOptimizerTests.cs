using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Persistence.Maintenance;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Laneforge.App.IntegrationTests.Persistence.Maintenance;

public sealed class StoreOptimizerTests : IAsyncLifetime
{
    private readonly AppHarness _harness = AppHarness.Create().Build();

    public ValueTask InitializeAsync() => _harness.InitializeAsync();

    public ValueTask DisposeAsync() => _harness.DisposeAsync();

    [Fact]
    public void The_optimize_job_is_a_hosted_periodic_job()
    {
        _harness.Services.GetServices<IHostedService>().OfType<StoreOptimizeJob>().Should().ContainSingle();
    }

    [Fact]
    public async Task Optimize_leaves_planner_statistics_for_agent_events()
    {
        var session = await _harness.AddSessionAsync();
        await _harness.CommitAsync(work =>
        {
            for (var sequence = 1; sequence <= 500; sequence++)
            {
                var agentEvent = Seed.Event(session.Id);
                agentEvent.Sequence = sequence;
                work.Store.AgentEvents.Add(agentEvent);
            }
        });

        await using (var scope = _harness.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<StoreOptimizer>().RunAsync(TestContext.Current.CancellationToken);
        }

        _harness.WithConnection((_, connection) => connection.ReadStrings("SELECT tbl FROM sqlite_stat1 WHERE tbl = 'agent_events';"))
            .Should().NotBeEmpty();
    }
}

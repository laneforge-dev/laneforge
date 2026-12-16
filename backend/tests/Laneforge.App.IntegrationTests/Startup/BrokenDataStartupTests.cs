using Laneforge.Agents.Models.Identity;
using Laneforge.App.Costs.UsageLimits.Models;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Persistence;
using Laneforge.App.Startup;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Hosting;
using Laneforge.Testing.Store;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Startup;

public sealed class BrokenDataStartupTests
{
    [Fact]
    public async Task App_starts_with_unreadable_limits_settings_agents_and_folders()
    {
        await using var store = await TestStore.CreateAsync(TestContext.Current.CancellationToken);
        var repository = Seed.Repository(Path.Combine(store.DataRoot, "gone"));
        var lane = Seed.Lane(repository.Id, status: LaneStatus.Publishing);
        var session = Seed.Session(repository.Id, lane.Id);
        session.AgentId = new AgentId("removed-agent");
        session.ExternalSessionId = "ext-1";
        await using (var first = AppHarness.Create().WithStore(store).Build())
        {
            await first.InitializeAsync();
            await first.CommitAsync(work =>
            {
                work.Store.Repositories.Add(repository);
                work.Store.Lanes.Add(lane);
                work.Store.AgentSessions.Add(session);
                work.Store.UsageLimitSnapshots.Add(new UsageLimitSnapshotRecord { AgentId = session.AgentId, Payload = "{ broken", FetchedAt = Seed.Now });
            });
        }

        var settings = Directory.CreateDirectory(Path.Combine(store.DataRoot, "settings")).FullName;
        await File.WriteAllTextAsync(Path.Combine(settings, "general.json"), "{ broken", TestContext.Current.CancellationToken);

        await using var second = AppHarness.Create().WithStore(store).Build();
        await second.InitializeAsync();

        second.Services.GetRequiredService<AppStartupGate>().IsOpen.Should().BeTrue();
        (await second.SessionAsync(session.Id)).Status.Should().Be(AgentSessionStatusContract.Resumable);
        (await second.LoadAsync((data, token) => data.Lanes.FirstOrDefaultAsync(row => row.Id == lane.Id, token)))!.Status.Should().Be(LaneStatus.Publishing);
    }
}

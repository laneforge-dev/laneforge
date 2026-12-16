using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.AgentCatalog;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Sessions.Send;
using Laneforge.App.Sessions.Start;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Fakes;
using Laneforge.Testing.Hosting;
using Laneforge.Testing.Store;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Laneforge.App.IntegrationTests.Sessions;

public sealed class SessionRestartTests
{
    private static readonly AgentId Claude = new("claude-code");

    [Theory]
    [InlineData("hello", AgentSessionStatusContract.Idle)]
    [InlineData("SLOW", AgentSessionStatusContract.Running)]
    public async Task Graceful_shutdown_ends_the_agent_and_the_session_continues_after_the_restart(string prompt, AgentSessionStatusContract before)
    {
        await using var store = await TestStore.CreateAsync(TestContext.Current.CancellationToken);
        var world = await SessionWorld.CreateAsync(FakeAgent.Exclusive(), builder => UseRealAgents(builder, store));
        world.Lane.WorktreePath = Directory.CreateDirectory(Path.Combine(store.DataRoot, "worktree")).FullName;
        await world.Harness.CommitAsync(work => work.Store.Lanes.Update(world.Lane));
        var session = await world.Harness.SendAsync(new StartSessionCommand(Claude.Value, world.Lane.Id, prompt, null, null, null, []));
        await world.UntilAsync(async () => (await world.Harness.EventsAsync(session.Id)).Any(row => row.Kind == "text"));
        await world.UntilStatusAsync(session.Id, before);
        var externalId = (await world.Harness.SessionAsync(session.Id)).ExternalSessionId;

        await world.DisposeAsync();
        await using var restarted = UseRealAgents(AppHarness.Create(), store).Build();
        await restarted.InitializeAsync();

        externalId.Should().NotBeNullOrEmpty();
        var recovered = await restarted.SessionAsync(session.Id);
        recovered.Status.Should().Be(AgentSessionStatusContract.Resumable);
        recovered.ExternalSessionId.Should().Be(externalId);
        (await restarted.EventsAsync(session.Id)).Should().NotContain(row => row.Kind == "error");
        var resumed = await restarted.SendAsync(new SendMessageCommand(session.Id, "again", []));
        resumed.IsLive.Should().BeTrue();
        resumed.ExternalSessionId.Should().Be(externalId);
    }

    private static AppHarnessBuilder UseRealAgents(AppHarnessBuilder builder, TestStore store) =>
        builder.WithStore(store).WithServices(services =>
        {
            services.RemoveAll<IAgentFactory>();
            services.AddSingleton<IAgentFactory, RegisteredAgentFactory>();
            services.RemoveAll<IAgentAvailability>();
            services.AddSingleton<IAgentAvailability, ReadyAgents>();
            services.RemoveAll<ISettings<AgentsSettings>>();
            services.AddSingleton<ISettings<AgentsSettings>>(new InMemorySettings<AgentsSettings>(new AgentsSettings
            {
                Agents = new Dictionary<string, AgentEntrySettings>
                {
                    [Claude.Value] = new() { ExecutablePath = FakeAgentExecutables.Claude, HomePath = Path.Combine(store.DataRoot, "claude-home") }
                }
            }));
        });
}

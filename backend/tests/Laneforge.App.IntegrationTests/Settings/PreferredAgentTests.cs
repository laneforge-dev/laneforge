using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Installation;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.Settings.Get;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Settings;

public sealed class PreferredAgentTests : IAsyncLifetime
{
    private readonly FakeAgent _first = FakeAgent.Exclusive("first");
    private readonly FakeAgent _second = FakeAgent.Shared("second");
    private readonly AppHarness _harness;

    public PreferredAgentTests()
    {
        _harness = AppHarness.Create().WithFakeAgent(_first).WithFakeAgent(_second).Build();
    }

    public ValueTask InitializeAsync() => _harness.InitializeAsync();

    public ValueTask DisposeAsync() => _harness.DisposeAsync();

    [Fact]
    public async Task Known_stored_agent_is_returned_without_a_hint()
    {
        NotReady(_second);
        await StoreAsync("second");

        var settings = await _harness.QueryAsync(new GetSettingsQuery());

        settings.PreferredAgent.Should().Be("second");
        settings.MissingPreferredAgent.Should().BeNull();
    }

    [Fact]
    public async Task Unknown_stored_agent_falls_back_to_the_first_usable_agent_with_a_hint()
    {
        NotReady(_first);
        _second.Installation.Returns(Readiness(_second, AgentReadinessState.Warning));
        await StoreAsync("gone");

        var settings = await _harness.QueryAsync(new GetSettingsQuery());

        settings.PreferredAgent.Should().Be("second");
        settings.MissingPreferredAgent.Should().Be("gone");
    }

    [Fact]
    public async Task Without_a_usable_agent_the_first_agent_is_returned_with_a_hint()
    {
        NotReady(_first);
        NotReady(_second);
        await StoreAsync("gone");

        var settings = await _harness.QueryAsync(new GetSettingsQuery());

        settings.PreferredAgent.Should().Be("first");
        settings.MissingPreferredAgent.Should().Be("gone");
    }

    [Fact]
    public async Task Without_a_stored_agent_the_first_ready_agent_is_returned_without_a_hint()
    {
        NotReady(_first);

        var settings = await _harness.QueryAsync(new GetSettingsQuery());

        settings.PreferredAgent.Should().Be("second");
        settings.MissingPreferredAgent.Should().BeNull();
    }

    private Task StoreAsync(string agentId) =>
        _harness.Services.GetRequiredService<ISettings<GeneralSettings>>()
            .SaveAsync(new GeneralSettings { PreferredAgent = agentId }, TestContext.Current.CancellationToken);

    private static void NotReady(FakeAgent agent) => agent.Installation.Returns(Readiness(agent, AgentReadinessState.NotReady));

    private static AgentReadiness Readiness(FakeAgent agent, AgentReadinessState state) =>
        new(agent.Descriptor.Id, state, null, state.ToString(), null, null, null, [], DateTimeOffset.UnixEpoch);
}

using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Installation;
using Laneforge.App.Abstraction.AgentCatalog;
using Laneforge.App.AgentCatalog;
using Laneforge.App.Runtime.CacheKeys;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.AgentCatalog.Models;
using Laneforge.Contracts.Events;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Async;
using Laneforge.Testing.Events;
using Laneforge.Testing.Hosting;
using Laneforge.Testing.Texts;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.AgentCatalog;

public sealed class AgentAvailabilityTests : IAsyncLifetime
{
    private readonly FakeAgent _agent = FakeAgent.Exclusive();
    private readonly AppHarness _harness;

    public AgentAvailabilityTests() => _harness = AppHarness.Create().WithFakeAgent(_agent).Build();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private IAgentAvailability Availability => _harness.Services.GetRequiredService<IAgentAvailability>();

    public async ValueTask InitializeAsync()
    {
        await _harness.InitializeAsync();
        await Eventually.UntilAsync(() => _agent.Installation.Inspections > 0, TestTimeouts.Default);
        await Availability.RecheckAsync(_agent.Descriptor.Id, Token);
    }

    public ValueTask DisposeAsync() => _harness.DisposeAsync();

    [Fact]
    public async Task The_result_is_reused_until_it_expires()
    {
        var before = _agent.Installation.Inspections;

        await Availability.GetAsync(_agent.Descriptor.Id, Token);
        await Availability.GetAsync(_agent.Descriptor.Id, Token);
        _agent.Installation.Inspections.Should().Be(before);

        _harness.Time.Advance(default(AgentReadinessKey).Options.Lifetime!.Value + TimeSpan.FromSeconds(1));
        await Availability.GetAsync(_agent.Descriptor.Id, Token);
        _agent.Installation.Inspections.Should().Be(before + 1);
    }

    [Fact]
    public async Task A_recheck_replaces_the_stored_result()
    {
        Report(AgentReadinessState.NotReady);

        (await Availability.GetAsync(_agent.Descriptor.Id, Token)).Readiness.State.Should().Be(AgentReadinessState.Ready);
        (await Availability.RecheckAsync(_agent.Descriptor.Id, Token)).Readiness.State.Should().Be(AgentReadinessState.NotReady);
        (await Availability.GetAsync(_agent.Descriptor.Id, Token)).Readiness.State.Should().Be(AgentReadinessState.NotReady);
    }

    [Fact]
    public async Task The_guard_always_checks_again_and_updates_the_stored_result()
    {
        Report(AgentReadinessState.NotReady);

        var act = () => Availability.EnsureReadyAsync(_agent.Descriptor.Id, Token);

        (await act.Should().ThrowAsync<AgentUnavailableException>()).Which.Values.Should().Contain("reason", "Test.Text").And.Contain("agentId", _agent.Descriptor.Id.Value);
        (await Availability.GetAsync(_agent.Descriptor.Id, Token)).Readiness.State.Should().Be(AgentReadinessState.NotReady);
    }

    [Fact]
    public async Task A_failed_guard_publishes_the_changed_availability()
    {
        Report(AgentReadinessState.NotReady);

        var act = () => Availability.EnsureReadyAsync(_agent.Descriptor.Id, Token);

        await act.Should().ThrowAsync<AgentUnavailableException>();
        _harness.ClientEvents.Published<AgentAvailabilityChangedEvent>().Should().Contain(changed =>
            changed.Agent.AgentId == _agent.Descriptor.Id.Value && changed.Agent.Readiness.State == AgentReadinessStateContract.NotReady);
    }

    [Theory]
    [InlineData(AgentReadinessState.Ready)]
    [InlineData(AgentReadinessState.Warning)]
    [InlineData(AgentReadinessState.CheckFailed)]
    public async Task Only_not_ready_blocks_an_agent(AgentReadinessState state)
    {
        Report(state);

        var act = () => Availability.EnsureReadyAsync(_agent.Descriptor.Id, Token);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Changed_agent_settings_start_a_new_check_and_publish_it()
    {
        Report(AgentReadinessState.Warning);
        var settings = new AgentsSettings().WithExecutablePath(_agent.Descriptor.Id, "/opt/fake");

        await _harness.Services.GetRequiredService<ISettings<AgentsSettings>>().SaveAsync(settings, Token);

        await Eventually.UntilAsync(
            () => _harness.ClientEvents.Published<AgentAvailabilityChangedEvent>().Any(changed =>
                changed.Agent.AgentId == _agent.Descriptor.Id.Value && changed.Agent.Readiness.State == AgentReadinessStateContract.Warning),
            TestTimeouts.Default,
            Token);
    }

    private void Report(AgentReadinessState state) =>
        _agent.Installation.Returns(new AgentReadiness(_agent.Descriptor.Id, state, null, TestText.Of("Reported."), null, null, null, [], DateTimeOffset.UnixEpoch));
}

using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Installation;
using Laneforge.App.Abstraction.AgentCatalog;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.Sessions.ChangeModel;
using Laneforge.App.Sessions.Start;
using Laneforge.App.Settings.Get;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Settings.Models;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Texts;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Sessions;

public sealed class LastUsedAgentTests
{
    private readonly FakeAgent _first = FakeAgent.Exclusive("first");
    private readonly FakeAgent _second = FakeAgent.Exclusive("second");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Starting_a_session_records_the_agent_model_and_effort()
    {
        await using var world = await CreateAsync();

        await world.Harness.SendAsync(new StartSessionCommand("second", world.Lane.Id, "one", null, [], "opus", "high"));

        (await world.Harness.QueryAsync(new GetSettingsQuery())).LastUsed.Should().Be(new AgentModelChoiceContract("second", "opus", "high"));
    }

    [Fact]
    public async Task Changing_the_model_records_the_new_choice()
    {
        _first.Sessions.NextSession(new FakeAgentScript().Then(AgentEvents.Status(AgentStatus.Idle)));
        await using var world = await CreateAsync();
        var session = await world.Harness.SendAsync(new StartSessionCommand("first", world.Lane.Id, "one", null, [], "opus", "high"));
        await world.UntilStatusAsync(session.Id, AgentSessionStatusContract.Idle);

        await world.Harness.SendAsync(new ChangeSessionModelCommand(session.Id, "sonnet", "low"));

        (await world.Harness.QueryAsync(new GetSettingsQuery())).LastUsed.Should().Be(new AgentModelChoiceContract("first", "sonnet", "low"));
    }

    [Fact]
    public async Task Start_without_an_agent_uses_the_last_used_agent_model_and_effort()
    {
        await using var world = await CreateAsync();
        await StoreAsync(world, "second", "sonnet", "low");

        var started = await world.Harness.SendAsync(new StartSessionCommand(null, world.Lane.Id, "one", null, [], null, null));

        started.AgentId.Should().Be("second");
        started.Model.Should().Be("sonnet");
        started.Effort.Should().Be("low");
        var options = _second.Sessions.Options.Should().ContainSingle().Which;
        options.Model.Should().Be("sonnet");
        options.Effort.Should().Be("low");
        _first.Sessions.Options.Should().BeEmpty();
    }

    [Fact]
    public async Task Start_without_an_agent_falls_back_to_the_first_ready_agent_when_the_last_used_is_not_ready()
    {
        await using var world = await CreateAsync();
        await StoreAsync(world, "second", "sonnet", "low");
        await ReportAsync(world, _second, AgentReadinessState.NotReady);

        var started = await world.Harness.SendAsync(new StartSessionCommand(null, world.Lane.Id, "one", null, [], null, null));

        started.AgentId.Should().Be("first");
        started.Model.Should().BeNull();
        started.Effort.Should().BeNull();
    }

    [Fact]
    public async Task Start_without_an_agent_and_without_a_last_used_choice_takes_the_first_ready_agent()
    {
        await using var world = await CreateAsync();
        await ReportAsync(world, _first, AgentReadinessState.NotReady);

        var started = await world.Harness.SendAsync(new StartSessionCommand(null, world.Lane.Id, "one", null, [], null, null));

        started.AgentId.Should().Be("second");
        started.Model.Should().BeNull();
        (await world.Harness.QueryAsync(new GetSettingsQuery())).LastUsed.Should().Be(new AgentModelChoiceContract("second", null, null));
    }

    private Task<SessionWorld> CreateAsync() => SessionWorld.CreateAsync(_first, builder => builder.WithFakeAgent(_second));

    private static Task StoreAsync(SessionWorld world, string agentId, string? model, string? effort) =>
        world.Harness.Services.GetRequiredService<ISettings<LastUsedAgentSettings>>()
            .SaveAsync(new LastUsedAgentSettings { AgentId = agentId, Model = model, Effort = effort }, Token);

    private static async Task ReportAsync(SessionWorld world, FakeAgent agent, AgentReadinessState state)
    {
        agent.Installation.Returns(new AgentReadiness(agent.Descriptor.Id, state, null, TestText.Of(state.ToString()), null, null, null, [], DateTimeOffset.UnixEpoch));
        await world.Harness.Services.GetRequiredService<IAgentAvailability>().RecheckAsync(agent.Descriptor.Id, Token);
    }
}

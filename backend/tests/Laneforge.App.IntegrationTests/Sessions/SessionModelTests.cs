using Laneforge.Agents.Models.Events;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.Mediator;
using Laneforge.App.Sessions.ChangeModel;
using Laneforge.App.Sessions.Send;
using Laneforge.App.Sessions.Start;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;

namespace Laneforge.App.IntegrationTests.Sessions;

public sealed class SessionModelTests
{
    [Fact]
    public async Task Start_with_a_model_and_effort_persists_them_and_passes_them_to_the_agent()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await SessionWorld.CreateAsync(agent);

        var started = await world.Harness.SendAsync(new StartSessionCommand(agent.Id().Value, world.Lane.Id, "one", null, [], "opus", "high"));

        started.Model.Should().Be("opus");
        started.Effort.Should().Be("high");
        var stored = await world.OnlySessionAsync();
        stored.Model.Should().Be("opus");
        stored.Effort.Should().Be("high");
        var options = agent.Sessions.Options.Should().ContainSingle().Which;
        options.Model.Should().Be("opus");
        options.Effort.Should().Be("high");
    }

    [Fact]
    public async Task Start_without_a_model_keeps_the_agent_default()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await SessionWorld.CreateAsync(agent);

        var started = await world.StartAsync("one");

        started.Model.Should().BeNull();
        started.Effort.Should().BeNull();
        var options = agent.Sessions.Options.Should().ContainSingle().Which;
        options.Model.Should().BeNull();
        options.Effort.Should().BeNull();
    }

    [Fact]
    public async Task Start_with_an_unknown_effort_is_rejected()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await SessionWorld.CreateAsync(agent);

        var act = () => world.Harness.SendAsync(new StartSessionCommand(agent.Id().Value, world.Lane.Id, "one", null, [], "opus", "extreme"));

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Changing_the_model_persists_it_and_applies_it_to_the_live_session_before_the_next_turn()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(new FakeAgentScript().Then(AgentEvents.Status(AgentStatus.Idle)).Then(AgentEvents.Status(AgentStatus.Idle)));
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.StartAsync("one");
        await world.UntilStatusAsync(session.Id, AgentSessionStatusContract.Idle);

        var changed = await world.Harness.SendAsync(new ChangeSessionModelCommand(session.Id, "sonnet", "low"));
        await world.Harness.SendAsync(new SendMessageCommand(session.Id, "two", []));

        changed.Model.Should().Be("sonnet");
        changed.Effort.Should().Be("low");
        var live = agent.Sessions.Created.Should().ContainSingle().Which;
        live.ModelChanges.Should().Equal(new FakeModelChange("sonnet", "low"));
        live.Sent.Select(prompt => prompt.Text).Should().Equal("one", "two");
        (await world.Harness.SessionAsync(session.Id)).Model.Should().Be("sonnet");
    }

    [Fact]
    public async Task Changing_back_to_the_default_clears_the_model()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await SessionWorld.CreateAsync(agent);
        var started = await world.Harness.SendAsync(new StartSessionCommand(agent.Id().Value, world.Lane.Id, "one", null, [], "opus", "max"));

        var changed = await world.Harness.SendAsync(new ChangeSessionModelCommand(started.Id, null, null));

        changed.Model.Should().BeNull();
        changed.Effort.Should().BeNull();
        agent.Sessions.Created.Should().ContainSingle().Which.ModelChanges.Should().Equal(new FakeModelChange(null, null));
    }

    [Fact]
    public async Task A_relaunched_session_starts_with_the_stored_model()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.AddManagedAsync("external-1", AgentSessionStatusContract.Idle);
        await world.Harness.SendAsync(new ChangeSessionModelCommand(session.Id, "haiku", null));

        await world.Harness.SendAsync(new SendMessageCommand(session.Id, "hello", []));

        var options = agent.Sessions.Options.Should().ContainSingle().Which;
        options.Model.Should().Be("haiku");
        options.Effort.Should().BeNull();
        agent.Sessions.Resumed.Should().Equal("external-1");
    }
}

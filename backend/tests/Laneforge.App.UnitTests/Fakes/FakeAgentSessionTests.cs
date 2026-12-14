using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Sessions;
using Laneforge.Testing.Agents;

namespace Laneforge.App.UnitTests.Fakes;

public sealed class FakeAgentSessionTests
{
    [Fact]
    public async Task Session_emits_events_in_order()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(new FakeAgentScript().Then(AgentEvents.Text("Hello"), AgentEvents.Status(AgentStatus.Idle)));
        var session = await ((IAgent)agent).Sessions.StartAsync(
            new AgentSessionOptions("/repo", AgentModes.Default, AgentSettings.Default), CancellationToken.None);

        await session.SendAsync(new AgentPrompt("Hi", []), CancellationToken.None);
        ((FakeAgentSession)session).Complete();

        List<AgentEvent> events = [];
        await foreach (var agentEvent in session.Events(CancellationToken.None))
        {
            events.Add(agentEvent);
        }

        events.Select(AgentEventKinds.Of).Should().Equal("prompt", "text", "status", "status");
        events.OfType<StatusChanged>().Select(status => status.Status).Should().Equal(AgentStatus.Idle, AgentStatus.Stopped);
    }
}

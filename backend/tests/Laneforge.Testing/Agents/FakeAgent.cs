using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Abstraction.Parts;
using Laneforge.Agents.Models.Identity;

namespace Laneforge.Testing.Agents;

public sealed class FakeAgent : IAgent
{
    public FakeAgent(AgentDescriptor descriptor)
    {
        Descriptor = descriptor;
        Installation = new FakeAgentInstallation(descriptor.Id);
        Sessions = new FakeAgentSessions();
        ObservedSessions = new FakeAgentObservedSessions();
        LiveSessions = new FakeAgentLiveSessions(descriptor.LiveMode, Sessions);
        UsageLimits = new FakeAgentUsageLimits(descriptor.HasUsageLimits);
        Launcher = new FakeAgentLauncher(descriptor.Id);
        Hooks = new FakeAgentHooks(descriptor.Id);
        Attachments = new FakeAgentAttachments();
        Transcripts = new FakeAgentTranscripts(descriptor.Id);
        Models = new FakeAgentModels();
    }

    public AgentDescriptor Descriptor { get; }
    public FakeAgentInstallation Installation { get; }
    public FakeAgentSessions Sessions { get; }
    public FakeAgentObservedSessions ObservedSessions { get; }
    public FakeAgentLiveSessions LiveSessions { get; }
    public FakeAgentUsageLimits UsageLimits { get; }
    public FakeAgentLauncher Launcher { get; }
    public FakeAgentHooks Hooks { get; }
    public FakeAgentAttachments Attachments { get; }
    public FakeAgentTranscripts Transcripts { get; }
    public FakeAgentModels Models { get; }

    IAgentInstallation IAgent.Installation => Installation;
    IAgentSessions IAgent.Sessions => Sessions;
    IAgentObservedSessions IAgent.ObservedSessions => ObservedSessions;
    IAgentLiveSessions IAgent.LiveSessions => LiveSessions;
    IAgentUsageLimits IAgent.UsageLimits => UsageLimits;
    IAgentLauncher IAgent.Launcher => Launcher;
    IAgentHooks IAgent.Hooks => Hooks;
    IAgentAttachments IAgent.Attachments => Attachments;
    IAgentTranscripts IAgent.Transcripts => Transcripts;
    IAgentModels IAgent.Models => Models;

    public static FakeAgent Exclusive(string id = "fake-exclusive") =>
        new(new AgentDescriptor(new AgentId(id), "Fake Exclusive", id, id, AgentLiveMode.Exclusive, false, true));

    public static FakeAgent Shared(string id = "fake-shared") =>
        new(new AgentDescriptor(new AgentId(id), "Fake Shared", id, id, AgentLiveMode.Shared, true, true));
}

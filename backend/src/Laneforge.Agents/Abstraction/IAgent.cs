namespace Laneforge.Agents.Abstraction;

public interface IAgent
{
    AgentDescriptor Descriptor { get; }
    IAgentInstallation Installation { get; }
    IAgentSessions Sessions { get; }
    IAgentObservedSessions ObservedSessions { get; }
    IAgentLiveSessions LiveSessions { get; }
    IAgentUsageLimits UsageLimits { get; }
    IAgentLauncher Launcher { get; }
    IAgentHooks Hooks { get; }
    IAgentAttachments Attachments { get; }
    IAgentTranscripts Transcripts { get; }
    IAgentModels Models { get; }
}

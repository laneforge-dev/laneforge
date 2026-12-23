using Laneforge.Agents.Claude.Attachments;
using Laneforge.Agents.Claude.Hooks;
using Laneforge.Agents.Claude.Installation;
using Laneforge.Agents.Claude.Launcher;
using Laneforge.Agents.Claude.LiveSessions;
using Laneforge.Agents.Claude.Catalog;
using Laneforge.Agents.Claude.Observed;
using Laneforge.Agents.Claude.Sessions;
using Laneforge.Agents.Claude.Transcripts;
using Laneforge.Agents.Claude.UsageLimits;

namespace Laneforge.Agents.Claude;

[SingletonService(typeof(IAgent))]
internal sealed class ClaudeAgent(
    ClaudeInstallation installation,
    ClaudeSessions sessions,
    ClaudeObservedSessions observedSessions,
    ClaudeLiveSessions liveSessions,
    ClaudeUsageLimits usageLimits,
    ClaudeLauncher launcher,
    ClaudeHooks hooks,
    ClaudeAttachments attachments,
    ClaudeTranscripts transcripts,
    ClaudeModels models) : IAgent
{
    public const string DisplayName = "Claude";

    public static readonly AgentId Id = new("claude-code");

    public static readonly AgentDescriptor Definition = new(
        Id, DisplayName, "claude", "claude", AgentLiveMode.Exclusive, CanForkActiveSession: false, HasUsageLimits: true);

    public AgentDescriptor Descriptor => Definition;

    public IAgentInstallation Installation => installation;

    public IAgentSessions Sessions => sessions;

    public IAgentObservedSessions ObservedSessions => observedSessions;

    public IAgentLiveSessions LiveSessions => liveSessions;

    public IAgentUsageLimits UsageLimits => usageLimits;

    public IAgentLauncher Launcher => launcher;

    public IAgentHooks Hooks => hooks;

    public IAgentAttachments Attachments => attachments;

    public IAgentTranscripts Transcripts => transcripts;

    public IAgentModels Models => models;
}

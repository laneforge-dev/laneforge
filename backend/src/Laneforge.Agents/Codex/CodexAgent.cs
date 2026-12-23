using Laneforge.Agents.Codex.Attachments;
using Laneforge.Agents.Codex.Hooks;
using Laneforge.Agents.Codex.Installation;
using Laneforge.Agents.Codex.Launcher;
using Laneforge.Agents.Codex.LiveSessions;
using Laneforge.Agents.Codex.Catalog;
using Laneforge.Agents.Codex.Observed;
using Laneforge.Agents.Codex.Sessions;
using Laneforge.Agents.Codex.Transcripts;
using Laneforge.Agents.Codex.UsageLimits;

namespace Laneforge.Agents.Codex;

[SingletonService(typeof(IAgent))]
internal sealed class CodexAgent(
    CodexInstallation installation,
    CodexSessions sessions,
    CodexObservedSessions observedSessions,
    CodexLiveSessions liveSessions,
    CodexUsageLimits usageLimits,
    CodexLauncher launcher,
    CodexHooks hooks,
    CodexAttachments attachments,
    CodexTranscripts transcripts,
    CodexModels models) : IAgent
{
    public const string DisplayName = "Codex";

    public static readonly AgentId Id = new("codex");

    public static readonly AgentDescriptor Definition = new(
        Id, DisplayName, "codex", "codex", AgentLiveMode.Shared, CanForkActiveSession: true, HasUsageLimits: true);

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

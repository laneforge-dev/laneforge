using System.Buffers;
using Laneforge.Agents.Codex.Parsing;
using Laneforge.Agents.Common.Hooks;

namespace Laneforge.Agents.Codex.Hooks;

[SingletonService]
internal sealed class CodexHooks(CodexPluginInstaller installer, CodexPluginStatus pluginStatus) : IAgentHooks
{
    public HookSpec Describe(AgentHookKind kind) => CodexHookKinds.Spec(kind);

    public AgentHookRequest Parse(AgentHookKind kind, ReadOnlyMemory<byte> payload)
    {
        if (!CodexHookKinds.Spec(kind).Supported)
        {
            throw new AgentHookUnsupportedException(CodexAgent.Id, kind);
        }

        if (kind == AgentHookKind.ShareFile)
        {
            return ShareFileHook.Parse(CodexAgent.Id, payload);
        }

        if (!JsonLine.TryRead(payload.Span, CodexJsonContext.Default.CodexHookPayloadJson, out var hook))
        {
            throw new AgentHookPayloadException(CodexAgent.Id, kind, "The hook payload is not a JSON object.");
        }

        if (hook.SessionId is not { Length: > 0 } sessionId)
        {
            return new IgnoredHookRequest(kind, payload);
        }

        return kind switch
        {
            AgentHookKind.SessionStart => new SessionStartedHookRequest(sessionId, hook.Cwd, payload),
            AgentHookKind.Stop => new TurnStoppedHookRequest(sessionId, hook.Cwd, hook.StopHookActive == true, payload),
            AgentHookKind.SessionEnd => new SessionEndedHookRequest(sessionId, hook.Cwd, payload),
            _ => new IgnoredHookRequest(kind, payload)
        };
    }

    public void Format(AgentHookRequest request, AgentHookResult result, IBufferWriter<byte> output)
    {
        switch (request, result)
        {
            case (TurnStoppedHookRequest, ContinueHookResult next):
                HookOutput.WriteBlock(output, next.Prompt);
                break;
            case (ShareFileHookRequest, _):
                ShareFileHook.Format(result, output);
                break;
            case (SessionStartedHookRequest, DefaultHookResult):
                HookOutput.WriteSessionStartContext(output, ShareFileTool.SessionStartHint);
                break;
        }
    }

    public Task<AgentHookInstallState> InspectAsync(AgentSettings settings, CancellationToken cancellationToken) =>
        pluginStatus.InspectAsync(settings, cancellationToken);

    public Task InstallAsync(AgentSettings settings, CancellationToken cancellationToken) => installer.InstallAsync(settings, cancellationToken);

    public Task TrustAsync(AgentSettings settings, CancellationToken cancellationToken) => installer.TrustAsync(settings, cancellationToken);

    public Task RemoveAsync(AgentSettings settings, CancellationToken cancellationToken) => installer.RemoveAsync(settings, cancellationToken);
}

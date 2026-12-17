using System.Buffers;
using Laneforge.Agents.Claude.Permissions;
using Laneforge.Agents.Common.Hooks;

namespace Laneforge.Agents.Claude.Hooks;

[SingletonService]
internal sealed class ClaudeHooks(ClaudePluginInstaller installer, ClaudePluginStatus pluginStatus) : IAgentHooks
{
    public HookSpec Describe(AgentHookKind kind) => ClaudeHookKinds.Spec(kind);

    public AgentHookRequest Parse(AgentHookKind kind, ReadOnlyMemory<byte> payload)
    {
        if (!ClaudeHookKinds.Spec(kind).Supported)
        {
            throw new AgentHookUnsupportedException(ClaudeAgent.Id, kind);
        }

        if (kind == AgentHookKind.ShareFile)
        {
            return ShareFileHook.Parse(ClaudeAgent.Id, payload);
        }

        if (!JsonLine.TryRead(payload.Span, ClaudeToolsJsonContext.Default.ClaudeHookPayloadJson, out var hook))
        {
            throw new AgentHookPayloadException(ClaudeAgent.Id, kind, HookPayloadProblem.NotAnObject);
        }

        if (hook.SessionId is not { Length: > 0 } sessionId)
        {
            return new IgnoredHookRequest(kind, payload);
        }

        return kind switch
        {
            AgentHookKind.SessionStart => new SessionStartedHookRequest(sessionId, hook.Cwd, payload),
            AgentHookKind.SessionEnd => new SessionEndedHookRequest(sessionId, hook.Cwd, payload),
            AgentHookKind.Stop => new TurnStoppedHookRequest(sessionId, hook.Cwd, hook.StopHookActive == true, payload),
            AgentHookKind.Wait => new WaitingHookRequest(sessionId, hook.Cwd, payload),
            AgentHookKind.PermissionRequest => ParsePermission(sessionId, hook, payload),
            AgentHookKind.Activity => ParseActivity(sessionId, hook, payload),
            _ => new IgnoredHookRequest(kind, payload)
        };
    }

    public void Format(AgentHookRequest request, AgentHookResult result, IBufferWriter<byte> output)
    {
        switch (request, result)
        {
            case (InputRequestedHookRequest input, AnswerHookResult { Answer: { } answer }):
                HookOutput.Write(output, new ClaudeHookAnswer(input, answer), static (writer, state) => ClaudePermissions.WriteResult(
                    writer,
                    ClaudePermissionChannel.Hook,
                    state.Request.Request.Kind,
                    ClaudeHookPayload.ToolInput(state.Request.Payload.Span),
                    ClaudeHookPayload.Suggestions(state.Request.Payload.Span),
                    state.Answer));
                break;
            case (TurnStoppedHookRequest, ContinueHookResult next):
                HookOutput.WriteBlock(output, next.Prompt);
                break;
            case (WaitingHookRequest, ContinueHookResult next):
                HookOutput.WriteText(output, next.Prompt);
                break;
            case (ShareFileHookRequest, _):
                ShareFileHook.Format(result, output);
                break;
            case (SessionStartedHookRequest, DefaultHookResult):
                HookOutput.WriteSessionStartContext(output, ClaudeShareFileHint.SessionStart);
                break;
        }
    }

    public Task<AgentHookInstallState> InspectAsync(AgentSettings settings, CancellationToken cancellationToken) =>
        pluginStatus.InspectAsync(settings, cancellationToken);

    public Task InstallAsync(AgentSettings settings, CancellationToken cancellationToken) => installer.InstallAsync(settings, cancellationToken);

    public Task TrustAsync(AgentSettings settings, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task RemoveAsync(AgentSettings settings, CancellationToken cancellationToken) => installer.RemoveAsync(settings, cancellationToken);

    private static AgentHookRequest ParsePermission(string sessionId, Protocol.Hooks.ClaudeHookPayloadJson hook, ReadOnlyMemory<byte> payload)
    {
        var input = ClaudeHookPayload.ToolInput(payload.Span);
        if (hook.ToolName is not { Length: > 0 } toolName || input.Length == 0 || input[0] != (byte)'{')
        {
            return new IgnoredHookRequest(AgentHookKind.PermissionRequest, payload);
        }

        var request = ClaudePermissions.ToRequest(
            hook.ToolUseId ?? Guid.NewGuid().ToString("N"),
            toolName,
            hook.ToolUseId,
            input,
            ClaudeHookPayload.Suggestions(payload.Span),
            hook.DecisionReason,
            hook.AgentId is { Length: > 0 });
        if (request.Kind == PendingInputKind.Question && request.Questions.Count == 0)
        {
            return new IgnoredHookRequest(AgentHookKind.PermissionRequest, payload);
        }

        return new InputRequestedHookRequest(sessionId, hook.Cwd, request, Fingerprint(hook.ToolUseId, input), payload);
    }

    private static AgentHookRequest ParseActivity(string sessionId, Protocol.Hooks.ClaudeHookPayloadJson hook, ReadOnlyMemory<byte> payload) =>
        hook.Event switch
        {
            "PostToolUse" or "PostToolUseFailure" or "PermissionDenied" when hook.ToolName is { Length: > 0 } toolName =>
                new ToolResolvedHookRequest(sessionId, hook.Cwd, toolName, hook.ToolUseId, Fingerprint(hook.ToolUseId, ClaudeHookPayload.ToolInput(payload.Span)), payload),
            "Elicitation" => new NoticeOpenedHookRequest(sessionId, hook.Cwd, Notice(hook), payload),
            "ElicitationResult" => new NoticeClosedHookRequest(sessionId, hook.Cwd, NoticeId(hook), payload),
            "UserPromptSubmit" or "Stop" => new InputsClosedHookRequest(sessionId, hook.Cwd, PendingInputStatus.AnsweredElsewhere, payload),
            "SessionEnd" => new InputsClosedHookRequest(sessionId, hook.Cwd, PendingInputStatus.SessionEnded, payload),
            _ => new IgnoredHookRequest(AgentHookKind.Activity, payload)
        };

    private static PendingInputRequest Notice(Protocol.Hooks.ClaudeHookPayloadJson hook) =>
        new(NoticeId(hook), PendingInputKind.Elicitation, PendingInputAction.ProvideServerInput, hook.Message, null, null, null, null, null, false, hook.AgentId is { Length: > 0 }, []);

    private static string NoticeId(Protocol.Hooks.ClaudeHookPayloadJson hook) => hook.ElicitationId ?? hook.McpServerName ?? "elicitation";

    private static string Fingerprint(string? toolUseId, ReadOnlySpan<byte> input) =>
        toolUseId is { Length: > 0 } ? toolUseId : HookPayloadHash.Of(input);
}

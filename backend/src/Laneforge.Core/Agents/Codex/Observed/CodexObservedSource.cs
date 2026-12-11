using System.Text.Json.Serialization.Metadata;
using Laneforge.Core.Agents.Codex;
using Laneforge.Core.Agents.Codex.Protocol.Items;
using Laneforge.Core.Agents.Codex.Protocol.Rollout;
using Laneforge.Core.Agents.Json;
using Laneforge.Core.Agents.Media;
using Laneforge.Core.Agents.Observed.Models;
using Laneforge.Core.Agents.Observed.Options;

namespace Laneforge.Core.Agents.Observed;

internal sealed class CodexObservedSource(IOptions<ObservedSessionsOptions> options)
    : ObservedSessionSourceBase<CodexRolloutLine, CodexObservedState>
{
    public override AgentVendor Vendor => AgentVendor.Codex;

    protected override string RootPath => options.Value.CodexSessionsPath;

    protected override JsonTypeInfo<CodexRolloutLine> LineTypeInfo => CodexJsonContext.Default.CodexRolloutLine;

    protected override IEnumerable<string> EnumerateCandidateFiles(string root) =>
        Directory.EnumerateFiles(root, "rollout-*.jsonl", SearchOption.AllDirectories);

    protected override void Apply(CodexObservedState state, CodexRolloutLine line)
    {
        state.Media.Cwd = state.Cwd;
        switch (line)
        {
            case CodexRolloutSessionMeta { Payload: { IsGuardianReview: true } }:
                state.IsGuardianReview = true;
                state.SessionId = null;
                break;
            case CodexRolloutSessionMeta { Payload: { } meta } when !state.IsGuardianReview:
                state.SessionId = meta.Id ?? state.SessionId;
                state.Cwd = meta.Cwd ?? state.Cwd;
                state.Branch = string.IsNullOrWhiteSpace(meta.Git?.Branch) ? state.Branch : meta.Git.Branch;
                break;
            case CodexRolloutTurnContext { Payload: { } context }:
                state.Cwd = context.Cwd ?? state.Cwd;
                state.Model = context.Model ?? state.Model;
                break;
            case CodexRolloutEventMsg { Payload: RolloutTokenCount { Info: { } info } }:
                if (TokenCountUsage(state, info, ObservedTimestamp.Parse(line.Timestamp)) is { } usage)
                {
                    state.Events.Add(new AgentEvent(
                        AgentEventKind.Usage,
                        InputTokens: usage.InputTokens + usage.CachedInputTokens,
                        OutputTokens: usage.OutputTokens,
                        Usage: usage));
                }

                break;
            case CodexRolloutResponseItem { Payload: RolloutMessageItem message }:
                var messageEvents = MessageEvents(message, state.Media).ToList();
                var prompted = messageEvents.Exists(agentEvent => agentEvent.Kind == AgentEventKind.Prompt);
                state.TurnCompleted &= !prompted;
                state.TurnPhase = prompted ? ObservedTurnPhase.Open : state.TurnPhase;
                state.Events.AddRange(messageEvents);
                break;
            case CodexRolloutEventMsg { Payload: RolloutTaskStarted }:
                state.TurnPhase = ObservedTurnPhase.Open;
                break;
            case CodexRolloutEventMsg { Payload: RolloutTaskComplete }:
                state.TurnCompleted = true;
                state.TurnPhase = ObservedTurnPhase.Ended;
                break;
            case CodexRolloutEventMsg { Payload: RolloutTurnAborted }:
                state.TurnPhase = ObservedTurnPhase.Ended;
                break;
            case CodexRolloutResponseItem { Payload: RolloutFunctionCall call }:
                state.TurnPhase = ObservedTurnPhase.Open;
                state.Events.AddRange(CodexRolloutTools.FunctionCall(call));
                break;
            case CodexRolloutResponseItem { Payload: RolloutCustomToolCall call }:
                state.TurnPhase = ObservedTurnPhase.Open;
                state.Events.AddRange(CodexRolloutTools.CustomToolCall(call));
                break;
            case CodexRolloutResponseItem { Payload: RolloutToolCallOutput output }:
                state.Events.AddRange(CodexRolloutTools.Output(output));
                break;
            case CodexRolloutResponseItem { Payload: RolloutImageGenerationCall generation }:
                if (generation.Id is not { Length: > 0 } generationId || state.ImageGenerationIds.Add(generationId))
                {
                    state.Events.AddRange(CodexRolloutTools.ImageGeneration(generation));
                }

                break;
            case CodexRolloutEventMsg { Payload: RolloutPatchApplyEnd patch }:
                state.Events.AddRange(CodexRolloutTools.PatchApplyEnd(patch, state.Media));
                break;
            case CodexRolloutEventMsg { Payload: RolloutWebSearchEnd search }:
                state.Events.AddRange(CodexRolloutTools.WebSearchEnd(search));
                break;
            case CodexRolloutEventMsg { Payload: RolloutMcpToolCallEnd call }:
                state.Events.AddRange(CodexRolloutTools.McpToolCallEnd(call));
                break;
            case CodexRolloutEventMsg { Payload: RolloutItemCompleted { Item: { } item } }
                when item is not (AgentMessageItem or UserMessageItem or ReasoningItem):
                if (item is not ImageGenerationItem { Id: { Length: > 0 } itemId } || state.ImageGenerationIds.Add(itemId))
                {
                    state.Events.AddRange(CodexEventParser.Item(item, state.Media));
                }

                break;
        }
    }

    protected override ObservedLogChunk Build(CodexObservedState state) =>
        new(state.SessionId, state.Cwd, null, null, state.Events, state.TurnCompleted, state.Branch, state.TurnPhase);

    private static AgentUsage? TokenCountUsage(CodexObservedState state, RolloutTokenInfo info, DateTimeOffset? occurredAt)
    {
        if (info.Total is { } total)
        {
            if (state.PreviousTotal is { } previous && total.TotalTokens == previous.TotalTokens)
            {
                return null;
            }

            state.PreviousTotal = total;
        }

        var last = info.Last;
        if (last is null || (last.InputTokens ?? 0) + (last.OutputTokens ?? 0) == 0)
        {
            return null;
        }

        return CodexUsage.Create(
            state.Model,
            last.InputTokens ?? 0,
            last.CachedInputTokens ?? 0,
            last.OutputTokens ?? 0,
            last.ReasoningOutputTokens ?? 0,
            last.InputTokens,
            info.ModelContextWindow,
            occurredAt);
    }

    private static IEnumerable<AgentEvent> MessageEvents(RolloutMessageItem message, AgentMediaScanner media)
    {
        if (message.Role is not ("user" or "assistant") || message.Content is not { } content)
        {
            return [];
        }

        var isUser = message.Role == "user";
        var textType = isUser ? "input_text" : "output_text";
        var kind = isUser ? AgentEventKind.Prompt : AgentEventKind.Text;
        var texts = content
            .Where(part => part.Type == textType)
            .Select(part => part.Text);
        if (isUser)
        {
            var liveMessages = texts.SelectMany(LiveMessageMarker.Extract).ToArray();
            if (liveMessages.Length > 0)
            {
                return [.. liveMessages.Select(text => new AgentEvent(AgentEventKind.Prompt, Text: text))];
            }
        }

        return
        [
            .. texts
                .Where(text => isUser ? ObservedPromptFilter.IsUserPrompt(text) : !string.IsNullOrEmpty(text))
                .Select(text => new AgentEvent(kind, Text: text, MediaCaptures: isUser ? null : media.Mentioned(text)))
        ];
    }
}

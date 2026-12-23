using Laneforge.Agents.Codex.Parsing;
using Laneforge.Agents.Codex.Protocol.Items;
using Laneforge.Agents.Codex.Protocol.Rollout;
using Laneforge.Agents.Common.Messages;
using Laneforge.Agents.Common.Observed;

namespace Laneforge.Agents.Codex.Observed;

internal static class CodexObservedParser
{
    public static void Apply(CodexObservedState state, CodexRolloutLine line, List<AgentEvent> events)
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
                    events.Add(new UsageReported(usage, CodexUsage.NoCost));
                }

                break;
            case CodexRolloutResponseItem { Payload: RolloutMessageItem message }:
                if (MessageEvents(message, state, events))
                {
                    state.Turn = ObservedTurn.Open;
                }

                break;
            case CodexRolloutEventMsg { Payload: RolloutTaskComplete }:
                state.Turn = ObservedTurn.Completed;
                break;
            case CodexRolloutEventMsg { Payload: RolloutTurnAborted }:
                state.Turn = ObservedTurn.Aborted;
                break;
            case CodexRolloutEventMsg { Payload: RolloutTaskStarted }:
                state.Turn = ObservedTurn.Open;
                break;
            case CodexRolloutResponseItem { Payload: RolloutFunctionCall call }:
                state.Turn = ObservedTurn.Open;
                CodexRolloutTools.FunctionCall(call, events);
                break;
            case CodexRolloutResponseItem { Payload: RolloutCustomToolCall call }:
                state.Turn = ObservedTurn.Open;
                CodexRolloutTools.CustomToolCall(call, events);
                break;
            case CodexRolloutResponseItem { Payload: RolloutToolCallOutput output }:
                CodexRolloutTools.Output(output, state, events);
                break;
            case CodexRolloutResponseItem { Payload: RolloutImageGenerationCall generation }:
                if (generation.Id is not { Length: > 0 } generationId || state.AddImageGeneration(generationId))
                {
                    CodexRolloutTools.ImageGeneration(generation, state.Media, events);
                }

                break;
            case CodexRolloutEventMsg { Payload: RolloutPatchApplyEnd patch }:
                CodexRolloutTools.PatchApplyEnd(patch, state, events);
                break;
            case CodexRolloutEventMsg { Payload: RolloutWebSearchEnd search }:
                CodexRolloutTools.WebSearchEnd(search, events);
                break;
            case CodexRolloutEventMsg { Payload: RolloutMcpToolCallEnd call }:
                CodexRolloutTools.McpToolCallEnd(call, events);
                break;
            case CodexRolloutEventMsg { Payload: RolloutItemCompleted { Item: { } item } }
                when item is not (AgentMessageItem or UserMessageItem or ReasoningItem):
                if (item is not ImageGenerationItem { Id: { Length: > 0 } itemId } || state.AddImageGeneration(itemId))
                {
                    CodexToolEvents.Item(item, state.Media, events);
                }

                break;
        }
    }

    private static AgentUsage? TokenCountUsage(CodexObservedState state, RolloutTokenInfo info, DateTimeOffset? occurredAt)
    {
        if (info.Total is { TotalTokens: { } totalTokens })
        {
            if (state.PreviousTotalTokens == totalTokens)
            {
                return null;
            }

            state.PreviousTotalTokens = totalTokens;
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

    private static bool MessageEvents(RolloutMessageItem message, CodexObservedState state, List<AgentEvent> events)
    {
        if (message.Role is not ("user" or "assistant") || message.Content is not { } content)
        {
            return false;
        }

        var isUser = message.Role == "user";
        var textType = isUser ? "input_text" : "output_text";
        var prompted = false;
        if (isUser)
        {
            var start = events.Count;
            foreach (var part in content)
            {
                if (part.Type == textType)
                {
                    foreach (var live in LiveMessageMarker.Extract(part.Text))
                    {
                        events.Add(new PromptSent(live, []));
                    }
                }
            }

            if (events.Count > start)
            {
                return true;
            }
        }

        foreach (var part in content)
        {
            if (part.Type != textType)
            {
                continue;
            }

            if (isUser)
            {
                if (ObservedPromptFilter.IsUserPrompt(part.Text))
                {
                    events.Add(new PromptSent(part.Text!, []));
                    prompted = true;
                }
            }
            else if (!string.IsNullOrEmpty(part.Text))
            {
                events.Add(new TextReceived(part.Text, state.Media.Mentioned(part.Text)));
            }
        }

        return prompted;
    }
}

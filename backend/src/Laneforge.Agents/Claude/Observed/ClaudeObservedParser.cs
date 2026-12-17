using Laneforge.Agents.Claude.Parsing;
using Laneforge.Agents.Claude.Protocol.Content;
using Laneforge.Agents.Claude.Protocol.Transcript;
using Laneforge.Agents.Common.Messages;
using Laneforge.Agents.Common.Observed;

namespace Laneforge.Agents.Claude.Observed;

internal static class ClaudeObservedParser
{
    private const string EndTurn = "end_turn";
    private const string StopSequence = "stop_sequence";
    private const string Refusal = "refusal";
    private const string InterruptMarker = "[Request interrupted by user";

    public static void Apply(ClaudeObservedState state, ClaudeTranscriptEntry entry, List<AgentEvent> events)
    {
        state.SessionId = entry.SessionId ?? state.SessionId;
        state.Cwd = entry.Cwd ?? state.Cwd;
        state.Media.Scanner.Cwd = state.Cwd;
        state.Branch = string.IsNullOrWhiteSpace(entry.GitBranch) ? state.Branch : entry.GitBranch;
        if (entry is ClaudeTranscriptAssistant { IsApiError: false } usageEntry
            && ClaudeContent.Usage(usageEntry.Message, ObservedTimestamp.Parse(entry.Timestamp), state.Branch) is { } usage)
        {
            state.Model = usage.Model ?? state.Model;
            AddUsage(state, usage, events);
        }

        if (entry.IsSidechain == true)
        {
            return;
        }

        switch (entry)
        {
            case ClaudeTranscriptUser user:
                var start = events.Count;
                UserEvents(user, state.Media, events);
                if (IsInterrupt(user))
                {
                    state.Turn = ObservedTurn.Aborted;
                }
                else if (events.Count > start)
                {
                    state.Turn = ObservedTurn.Open;
                }

                break;
            case ClaudeTranscriptAssistant assistant:
                ClaudeContent.Assistant(assistant.Message, assistant.IsApiError, state.Media, events);
                state.Turn = TurnAfter(assistant);
                break;
            case ClaudeTranscriptCostState { TotalCostUsd: { } cost }:
                state.TotalCost = cost;
                break;
            case ClaudeTranscriptCustomTitle title:
                state.CustomTitle = title.CustomTitle ?? state.CustomTitle;
                break;
            case ClaudeTranscriptAgentName name:
                state.AgentName = name.AgentName ?? state.AgentName;
                break;
        }
    }

    private static void AddUsage(ClaudeObservedState state, AgentUsage usage, List<AgentEvent> events)
    {
        var sameMessage = usage.MessageId is { } messageId && messageId == state.LastUsageMessageId;
        if (sameMessage && state.LastUsageIndex >= 0 && state.LastUsageIndex < events.Count
            && events[state.LastUsageIndex] is UsageReported first)
        {
            events[state.LastUsageIndex] = new UsageReported(
                usage with { OccurredAt = first.Usage.OccurredAt ?? usage.OccurredAt, Branch = first.Usage.Branch ?? usage.Branch },
                first.Cost);
            Remember(state, usage);
            return;
        }

        if (sameMessage)
        {
            var difference = usage with
            {
                InputTokens = Math.Max(0, usage.InputTokens - state.LastUsageInputTokens),
                CachedInputTokens = Math.Max(0, usage.CachedInputTokens - state.LastUsageCachedInputTokens),
                CacheWriteTokens = Math.Max(0, usage.CacheWriteTokens - state.LastUsageCacheWriteTokens),
                OutputTokens = Math.Max(0, usage.OutputTokens - state.LastUsageOutputTokens),
                CacheWriteLongTokens = 0
            };
            Remember(state, usage);
            if (difference.InputTokens + difference.CachedInputTokens + difference.CacheWriteTokens + difference.OutputTokens > 0)
            {
                state.LastUsageIndex = events.Count;
                events.Add(new UsageReported(difference, new AgentCost(null, null, AgentCostSource.Reported)));
            }

            return;
        }

        state.LastUsageMessageId = usage.MessageId;
        Remember(state, usage);
        state.LastUsageIndex = events.Count;
        events.Add(new UsageReported(usage, new AgentCost(null, null, AgentCostSource.Reported)));
    }

    private static void Remember(ClaudeObservedState state, AgentUsage usage)
    {
        state.LastUsageInputTokens = usage.InputTokens;
        state.LastUsageCachedInputTokens = usage.CachedInputTokens;
        state.LastUsageCacheWriteTokens = usage.CacheWriteTokens;
        state.LastUsageOutputTokens = usage.OutputTokens;
    }

    private static ObservedTurn TurnAfter(ClaudeTranscriptAssistant assistant) =>
        assistant switch
        {
            { IsApiError: true } => ObservedTurn.Aborted,
            { Message.StopReason: EndTurn } => ObservedTurn.Completed,
            { Message.StopReason: StopSequence or Refusal } => ObservedTurn.Aborted,
            _ => ObservedTurn.Open
        };

    private static bool IsInterrupt(ClaudeTranscriptUser user)
    {
        if (user.Message?.Content is not { } content)
        {
            return false;
        }

        if (content.Blocks is not { } blocks)
        {
            return IsInterruptText(content.Text);
        }

        foreach (var block in blocks)
        {
            if (block is ClaudeTextBlock { Text: var text } && IsInterruptText(text))
            {
                return true;
            }
        }

        return false;
    }

    private static void UserEvents(ClaudeTranscriptUser user, ClaudeMedia media, List<AgentEvent> events)
    {
        if (user.Message?.Content is not { } content)
        {
            return;
        }

        var start = events.Count;
        if (content.Blocks is not { } blocks)
        {
            if (!AddLiveMessages(content.Text, events) && user.IsMeta != true && IsPrompt(content.Text))
            {
                events.Add(Prompt(content.Text!));
            }

            return;
        }

        foreach (var block in blocks)
        {
            if (block is ClaudeTextBlock { Text: var text })
            {
                AddLiveMessages(text, events);
            }
        }

        if (events.Count > start || user.IsMeta == true)
        {
            return;
        }

        foreach (var block in blocks)
        {
            if (block is ClaudeTextBlock { Text: var text } && IsPrompt(text))
            {
                events.Add(Prompt(text!));
            }
        }

        ClaudeContent.ToolResults(user.Message, user.ToolUseResult, media, events);
    }

    private static bool AddLiveMessages(string? text, List<AgentEvent> events)
    {
        var messages = LiveMessageMarker.Extract(text);
        foreach (var message in messages)
        {
            events.Add(Prompt(message));
        }

        return messages.Count > 0;
    }

    private static PromptSent Prompt(string text) => new(text, []);

    private static bool IsPrompt(string? text) =>
        ObservedPromptFilter.IsUserPrompt(text) && !IsInterruptText(text);

    private static bool IsInterruptText(string? text) => text?.StartsWith(InterruptMarker, StringComparison.Ordinal) == true;
}

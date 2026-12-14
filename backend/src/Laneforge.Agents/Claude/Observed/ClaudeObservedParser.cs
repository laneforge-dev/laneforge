using Laneforge.Agents.Claude.Parsing;
using Laneforge.Agents.Claude.Protocol.Content;
using Laneforge.Agents.Claude.Protocol.Transcript;
using Laneforge.Agents.Common.Messages;
using Laneforge.Agents.Common.Observed;

namespace Laneforge.Agents.Claude.Observed;

internal static class ClaudeObservedParser
{
    private const string EndTurn = "end_turn";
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
                if (UserEvents(user, state.Media, events))
                {
                    state.TurnCompleted = false;
                }

                break;
            case ClaudeTranscriptAssistant assistant:
                ClaudeContent.Assistant(assistant.Message, assistant.IsApiError, state.Media, events);
                state.TurnCompleted |= assistant is { IsApiError: false, Message.StopReason: EndTurn };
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

    private static bool UserEvents(ClaudeTranscriptUser user, ClaudeMedia media, List<AgentEvent> events)
    {
        if (user.Message?.Content is not { } content)
        {
            return false;
        }

        var start = events.Count;
        if (content.Blocks is not { } blocks)
        {
            if (AddLiveMessages(content.Text, events))
            {
                return true;
            }

            if (user.IsMeta != true && IsPrompt(content.Text))
            {
                events.Add(Prompt(content.Text!));
            }

            return events.Count > start;
        }

        foreach (var block in blocks)
        {
            if (block is ClaudeTextBlock { Text: var text })
            {
                AddLiveMessages(text, events);
            }
        }

        if (events.Count > start)
        {
            return true;
        }

        if (user.IsMeta == true)
        {
            return false;
        }

        foreach (var block in blocks)
        {
            if (block is ClaudeTextBlock { Text: var text } && IsPrompt(text))
            {
                events.Add(Prompt(text!));
            }
        }

        var prompts = events.Count > start;
        ClaudeContent.ToolResults(user.Message, user.ToolUseResult, media, events);
        return prompts;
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
        ObservedPromptFilter.IsUserPrompt(text) && text?.StartsWith(InterruptMarker, StringComparison.Ordinal) != true;
}

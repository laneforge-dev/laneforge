using System.Text.Json.Serialization.Metadata;
using Laneforge.Core.Agents.ClaudeCode;
using Laneforge.Core.Agents.ClaudeCode.Protocol.Content;
using Laneforge.Core.Agents.ClaudeCode.Protocol.Transcript;
using Laneforge.Core.Agents.Json;
using Laneforge.Core.Agents.Observed.Models;
using Laneforge.Core.Agents.Observed.Options;

namespace Laneforge.Core.Agents.Observed;

internal sealed class ClaudeCodeObservedSource(IOptions<ObservedSessionsOptions> options)
    : ObservedSessionSourceBase<ClaudeTranscriptEntry, ClaudeCodeObservedState>
{
    private const string EndTurn = "end_turn";
    private const string InterruptMarker = "[Request interrupted by user";

    private static readonly string?[] TurnEndReasons = [EndTurn, "stop_sequence", "refusal"];

    public override AgentVendor Vendor => AgentVendor.ClaudeCode;

    protected override string RootPath => options.Value.ClaudeProjectsPath;

    protected override JsonTypeInfo<ClaudeTranscriptEntry> LineTypeInfo => ClaudeCodeJsonContext.Default.ClaudeTranscriptEntry;

    protected override IEnumerable<string> EnumerateCandidateFiles(string root) =>
        Directory.EnumerateDirectories(root)
            .SelectMany(projectFolder => Directory.EnumerateFiles(projectFolder, "*.jsonl", SearchOption.TopDirectoryOnly));

    protected override void Apply(ClaudeCodeObservedState state, ClaudeTranscriptEntry entry)
    {
        state.SessionId = entry.SessionId ?? state.SessionId;
        state.Cwd = entry.Cwd ?? state.Cwd;
        state.Media.Scanner.Cwd = state.Cwd;
        state.Branch = string.IsNullOrWhiteSpace(entry.GitBranch) ? state.Branch : entry.GitBranch;
        if (entry is ClaudeTranscriptAssistant { IsApiError: false } usageEntry
            && ClaudeCodeContent.Usage(usageEntry.Message, ObservedTimestamp.Parse(entry.Timestamp)) is { } usage)
        {
            AddUsage(state, usage with { Branch = state.Branch });
        }

        if (entry.IsSidechain == true)
        {
            return;
        }

        switch (entry)
        {
            case ClaudeTranscriptUser user:
                var userEvents = UserEvents(user, state.Media).ToList();
                state.TurnCompleted &= !userEvents.Exists(agentEvent => agentEvent.Kind == AgentEventKind.Prompt);
                state.TurnPhase = IsInterrupt(user)
                    ? ObservedTurnPhase.Ended
                    : userEvents.Count > 0 ? ObservedTurnPhase.Open : state.TurnPhase;
                state.Events.AddRange(userEvents);
                break;
            case ClaudeTranscriptAssistant assistant:
                state.Events.AddRange(ClaudeCodeContent.Assistant(assistant.Message, assistant.IsApiError, state.Media));
                state.TurnCompleted |= assistant is { IsApiError: false, Message.StopReason: EndTurn };
                state.TurnPhase = assistant.IsApiError || TurnEndReasons.Contains(assistant.Message?.StopReason)
                    ? ObservedTurnPhase.Ended
                    : ObservedTurnPhase.Open;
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

    protected override ObservedLogChunk Build(ClaudeCodeObservedState state) =>
        new(state.SessionId, state.Cwd, state.CustomTitle ?? state.AgentName, state.TotalCost, state.Events, state.TurnCompleted, state.Branch, state.TurnPhase);

    private static bool IsInterrupt(ClaudeTranscriptUser user) =>
        user.Message?.Content is { } content
        && (content.Blocks is { } blocks
                ? blocks.OfType<ClaudeTextBlock>().Select(block => block.Text)
                : [content.Text])
            .Any(IsInterruptText);

    private static bool IsInterruptText(string? text) =>
        text?.StartsWith(InterruptMarker, StringComparison.Ordinal) == true;

    private static bool IsPrompt(string? text) =>
        ObservedPromptFilter.IsUserPrompt(text) && !IsInterruptText(text);

    private static void AddUsage(ClaudeCodeObservedState state, AgentUsage usage)
    {
        var usageEvent = new AgentEvent(
            AgentEventKind.Usage,
            InputTokens: usage.InputTokens,
            OutputTokens: usage.OutputTokens,
            Usage: usage);

        if (usage.MessageId is { } messageId && messageId == state.LastUsageMessageId && state.LastUsageIndex >= 0)
        {
            var first = state.Events[state.LastUsageIndex].Usage;
            state.Events[state.LastUsageIndex] = usageEvent with
            {
                Usage = usage with
                {
                    OccurredAt = first?.OccurredAt ?? usage.OccurredAt,
                    Branch = first?.Branch ?? usage.Branch
                }
            };
            return;
        }

        state.LastUsageMessageId = usage.MessageId;
        state.LastUsageIndex = state.Events.Count;
        state.Events.Add(usageEvent);
    }

    private static IEnumerable<AgentEvent> UserEvents(ClaudeTranscriptUser user, ClaudeCodeMedia media)
    {
        if (user.Message?.Content is not { } content)
        {
            return [];
        }

        var liveMessages = LiveMessages(content);
        if (liveMessages.Count > 0)
        {
            return liveMessages;
        }

        if (user.IsMeta == true)
        {
            return [];
        }

        if (content.Blocks is not { } blocks)
        {
            return IsPrompt(content.Text) ? [new AgentEvent(AgentEventKind.Prompt, Text: content.Text)] : [];
        }

        List<AgentEvent> events =
        [
            .. blocks
                .OfType<ClaudeTextBlock>()
                .Select(block => block.Text)
                .Where(IsPrompt)
                .Select(text => new AgentEvent(AgentEventKind.Prompt, Text: text))
        ];
        events.AddRange(ClaudeCodeContent.ToolResults(user.Message, user.ToolUseResult, media));
        return events;
    }

    private static List<AgentEvent> LiveMessages(ClaudeMessageContent content) =>
    [
        .. (content.Blocks is { } blocks ? blocks.OfType<ClaudeTextBlock>().Select(block => block.Text) : [content.Text])
            .SelectMany(LiveMessageMarker.Extract)
            .Select(text => new AgentEvent(AgentEventKind.Prompt, Text: text))
    ];
}

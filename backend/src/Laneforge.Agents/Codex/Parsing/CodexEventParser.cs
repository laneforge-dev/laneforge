using System.Text.Json;
using Laneforge.Agents.Codex.AppServer;
using Laneforge.Agents.Codex.Protocol.Items;
using Laneforge.Agents.Codex.Sessions;
using Laneforge.Agents.Codex.UsageLimits;

namespace Laneforge.Agents.Codex.Parsing;

internal static class CodexEventParser
{
    private const int MaxStartedItems = 256;

    public static void Parse(CodexMethod method, ReadOnlySpan<byte> parameters, CodexSessionState state, List<AgentEvent> events)
    {
        var context = CodexJsonContext.Default;
        switch (method)
        {
            case CodexMethod.TurnStarted:
                state.ActiveTurnId = JsonLine.TryRead(parameters, context.TurnStartedNotification, out var started) ? started.Turn?.Id : null;
                state.TurnStartTotal = state.LatestTotal;
                state.ReportedError = null;
                events.Add(new StatusChanged(AgentStatus.Running, state.ThreadId, null));
                break;
            case CodexMethod.ItemStarted:
                if (JsonLine.TryRead(parameters, context.ItemStartedNotification, out var itemStarted) && itemStarted.Item is { } startedItem)
                {
                    ItemStarted(startedItem, state, events);
                }

                break;
            case CodexMethod.ItemCompleted:
                if (JsonLine.TryRead(parameters, context.ItemCompletedNotification, out var completed) && completed.Item is { } item)
                {
                    ItemCompleted(item, state, events);
                }

                break;
            case CodexMethod.ThreadTokenUsageUpdated:
                if (JsonLine.TryRead(parameters, context.ThreadTokenUsageUpdatedNotification, out var tokens) && tokens.TokenUsage is { } usage)
                {
                    if (usage.Total is { } total)
                    {
                        state.LatestTotal = CodexTokenTotals.From(total);
                        state.HasTotals = true;
                    }

                    state.ContextTokens = usage.Last?.InputTokens ?? state.ContextTokens;
                    state.ContextWindow = usage.ModelContextWindow ?? state.ContextWindow;
                }

                break;
            case CodexMethod.TurnCompleted:
                TurnCompleted(parameters, state, events);
                break;
            case CodexMethod.Error:
                var error = JsonLine.TryRead(parameters, context.ErrorNotification, out var notification) ? notification : null;
                var message = error?.Error?.Message;
                var text = error?.Error?.AdditionalDetails is { } details ? $"{message} {details}".Trim() : message;
                if (error?.WillRetry == true)
                {
                    events.Add(new RetryScheduled(Detail: text));
                    break;
                }

                state.ReportedError = message;
                events.Add(new ErrorRaised(Detail: text));
                break;
            case CodexMethod.AccountRateLimitsUpdated:
                if (JsonLine.TryRead(parameters, context.RateLimitsUpdatedNotification, out var limits)
                    && CodexRateLimitsMapper.FromUpdate(limits.RateLimits) is { } reading)
                {
                    events.Add(new UsageLimitsReported(reading));
                }

                break;
        }
    }

    private static void ItemStarted(CodexThreadItem item, CodexSessionState state, List<AgentEvent> events)
    {
        if (item.Id is not { Length: > 0 } id)
        {
            return;
        }

        AgentEvent? started = item switch
        {
            ImageGenerationItem generation => CodexImageGeneration.ToolUse(id, CodexImageGeneration.InProgress, generation.RevisedPrompt, default),
            CommandExecutionItem command => CodexToolEvents.CommandStarted(id, command),
            _ => null
        };
        if (started is null)
        {
            return;
        }

        if (state.StartedItems.Count >= MaxStartedItems)
        {
            state.StartedItems.Clear();
        }

        state.StartedItems.Add(id);
        events.Add(started);
    }

    private static void ItemCompleted(CodexThreadItem item, CodexSessionState state, List<AgentEvent> events)
    {
        var start = events.Count;
        CodexToolEvents.Item(item, state.Media, events);
        if (item is ImageGenerationItem or CommandExecutionItem && item.Id is { Length: > 0 } id && state.StartedItems.Remove(id))
        {
            for (var index = events.Count - 1; index >= start; index--)
            {
                if (events[index] is ToolStarted)
                {
                    events.RemoveAt(index);
                }
            }
        }
    }

    private static void TurnCompleted(ReadOnlySpan<byte> parameters, CodexSessionState state, List<AgentEvent> events)
    {
        state.ActiveTurnId = null;
        if (state.HasTotals)
        {
            var usage = CodexUsage.FromCumulative(state.Model, state.LatestTotal, state.TurnStartTotal, state.ContextTokens, state.ContextWindow, null);
            events.Add(new UsageReported(usage, CodexUsage.NoCost));
        }

        var failed = JsonLine.TryRead(parameters, CodexJsonContext.Default.TurnCompletedNotification, out var completed) && completed.Turn is { Status: "failed" };
        var message = completed?.Turn?.Error?.Message;
        var alreadyReported = state.ReportedError is { } reported && (message ?? reported) == reported;
        state.ReportedError = null;
        if (failed && !alreadyReported)
        {
            events.Add(new ErrorRaised(Detail: message));
        }

        events.Add(new StatusChanged(AgentStatus.Idle, state.ThreadId, null));
        if (failed)
        {
            events.Add(new StatusChanged(AgentStatus.Failed, state.ThreadId, null));
        }
    }
}

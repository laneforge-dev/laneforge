using System.Text.Json;
using Laneforge.Agents.Claude.Permissions;
using Laneforge.Agents.Claude.Protocol.Stream;
using Laneforge.Agents.Claude.Sessions;
using Laneforge.Agents.Common.Json;

namespace Laneforge.Agents.Claude.Parsing;

internal static class ClaudeEventParser
{
    public static void Parse(ReadOnlySpan<byte> line, ClaudeSessionState state, List<AgentEvent> events)
    {
        if (!JsonLine.TryRead(line, ClaudeJsonContext.Default.ClaudeStreamMessage, out var message))
        {
            AgentsMetrics.ParseFailed(ClaudeAgent.Id);
            return;
        }

        if (message.SessionId is { Length: > 0 } sessionId)
        {
            state.ExternalSessionId = sessionId;
        }

        var before = events.Count;
        switch (message)
        {
            case ClaudeSystemMessage system:
                ParseSystem(system, state, events);
                break;
            case ClaudeAssistantMessage assistant:
                ParseAssistant(assistant, state, events);
                break;
            case ClaudeUserMessage user:
                ClaudeContent.ToolResults(user.Message, user.ToolUseResult, state.Media, events);
                break;
            case ClaudeResultMessage result:
                ParseResult(result, state, events);
                break;
            case ClaudeControlRequestMessage control:
                ParseControlRequest(control, state, events);
                break;
            case ClaudeControlCancelMessage { RequestId: { Length: > 0 } requestId } when state.Permissions.TryCancel(requestId):
                events.Add(new InputClosed(requestId, PendingInputStatus.Cancelled));
                break;
        }

        AgentsMetrics.Parsed(ClaudeAgent.Id, events.Count - before);
    }

    private static void ParseSystem(ClaudeSystemMessage system, ClaudeSessionState state, List<AgentEvent> events)
    {
        if (system.Subtype == "init")
        {
            state.Model = system.Model ?? state.Model;
            state.Media.Scanner.Cwd = system.Cwd ?? state.Media.Scanner.Cwd;
            events.Add(new StatusChanged(AgentStatus.Running, state.ExternalSessionId, null));
            return;
        }

        if (system.Subtype == "api_retry")
        {
            events.Add(new RetryScheduled(RetryText(system)));
        }
    }

    private static string RetryText(ClaudeSystemMessage system)
    {
        var reason = system.ErrorStatus is { } status
            ? $"HTTP {status}"
            : system.Error is { ValueKind: JsonValueKind.String } error && error.GetString() is { Length: > 0 } text && text != "unknown"
                ? text
                : null;
        var failed = reason is null ? "The API call failed." : $"The API call failed ({reason}).";
        var attempt = system.Attempt is { } number
            ? system.MaxRetries is { } max ? $" Retrying, attempt {number} of {max}." : $" Retrying, attempt {number}."
            : " Retrying.";
        return failed + attempt;
    }

    private static void ParseAssistant(ClaudeAssistantMessage assistant, ClaudeSessionState state, List<AgentEvent> events)
    {
        if (assistant.Message is { } message)
        {
            state.Model = message.Model ?? state.Model;
            if (message.Usage is { } usage)
            {
                state.ContextTokens = ClaudeContent.ContextTokens(usage);
            }
        }

        var start = events.Count;
        ClaudeContent.Assistant(assistant.Message, assistant.IsApiError, state.Media, events);
        if (!assistant.IsApiError)
        {
            return;
        }

        for (var index = events.Count - 1; index >= start; index--)
        {
            if (events[index] is ErrorRaised error)
            {
                state.ApiErrorText = error.Text;
                return;
            }
        }
    }

    private static void ParseResult(ClaudeResultMessage result, ClaudeSessionState state, List<AgentEvent> events)
    {
        var totalCost = result.TotalCostUsd;
        double? turnCost = null;
        if (totalCost is { } total)
        {
            turnCost = Math.Max(0, total - state.PreviousTotalCost);
            state.PreviousTotalCost = Math.Max(state.PreviousTotalCost, total);
        }

        if (ResultUsage(result, state) is { } usage)
        {
            events.Add(new UsageReported(usage, new AgentCost(turnCost, totalCost, AgentCostSource.Reported)));
        }

        var interrupted = state.InterruptRequested;
        state.InterruptRequested = false;
        var apiErrorText = state.ApiErrorText;
        state.ApiErrorText = null;
        var alreadyReported = apiErrorText is not null && (result.Result ?? apiErrorText) == apiErrorText;
        if (result.IsError == true && !interrupted && !alreadyReported)
        {
            events.Add(new ErrorRaised(result.Result ?? "The turn failed."));
        }

        events.Add(new StatusChanged(AgentStatus.Idle, state.ExternalSessionId, null));
    }

    private static AgentUsage? ResultUsage(ClaudeResultMessage result, ClaudeSessionState state)
    {
        if (result.Usage is not { } usage)
        {
            return null;
        }

        string? mainModel = null;
        long? contextWindow = null;
        var highest = double.MinValue;
        if (result.ModelUsage is { } models)
        {
            foreach (var (model, entry) in models)
            {
                var cost = entry.CostUsd ?? 0;
                if (cost > highest)
                {
                    highest = cost;
                    mainModel = model;
                    contextWindow = entry.ContextWindow;
                }
            }
        }

        return new AgentUsage(
            mainModel ?? state.Model,
            usage.InputTokens ?? 0,
            usage.CacheReadInputTokens ?? 0,
            usage.CacheCreationInputTokens ?? 0,
            usage.OutputTokens ?? 0,
            0,
            usage.CacheCreation?.OneHourInputTokens ?? 0,
            state.ContextTokens,
            contextWindow,
            null,
            null,
            null);
    }

    private static void ParseControlRequest(ClaudeControlRequestMessage control, ClaudeSessionState state, List<AgentEvent> events)
    {
        if (control is not { RequestId: { Length: > 0 } requestId, Request: { Subtype: "can_use_tool" } request })
        {
            return;
        }

        var input = JsonCopy.Raw(request.Input);
        var suggestions = JsonCopy.Raw(request.PermissionSuggestions);
        var inputRequest = ClaudePermissions.ToRequest(
            requestId,
            request.ToolName ?? "unknown",
            request.ToolUseId,
            input.Span,
            suggestions.Span,
            request.DecisionReason,
            request.AgentId is { Length: > 0 });
        state.Permissions.Open(requestId, new ClaudePendingPermission(inputRequest.Kind, input, suggestions));
        events.Add(new InputRequested(inputRequest));
    }
}

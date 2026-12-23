using System.Globalization;
using System.Text.Json;
using Laneforge.Agents.Claude.Catalog;
using Laneforge.Agents.Claude.Permissions;
using Laneforge.Agents.Claude.Protocol.Stream;
using Laneforge.Agents.Claude.Sessions;
using Laneforge.Agents.Claude.UsageLimits;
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
            case ClaudeRateLimitEventMessage { RateLimitInfo: var info } when ClaudeRateLimitEvents.Reading(info) is { } reading:
                events.Add(new UsageLimitsReported(reading));
                break;
        }

        AgentsMetrics.Parsed(ClaudeAgent.Id, events.Count - before);
    }

    private static void ParseSystem(ClaudeSystemMessage system, ClaudeSessionState state, List<AgentEvent> events)
    {
        if (system.Subtype == "init")
        {
            state.ResumePending = false;
            state.ResumeFailureReported = false;
            state.Model = system.Model ?? state.Model;
            state.TurnSelectedModel = state.SelectedModel;
            state.Media.Scanner.Cwd = system.Cwd ?? state.Media.Scanner.Cwd;
            events.Add(new StatusChanged(AgentStatus.Running, state.ExternalSessionId, null));
            return;
        }

        if (system.Subtype == "api_retry")
        {
            events.Add(Retry(system));
        }
    }

    private static RetryScheduled Retry(ClaudeSystemMessage system)
    {
        var error = system.Error is { ValueKind: JsonValueKind.String } value && value.GetString() is { Length: > 0 } text && text != "unknown" ? text : null;
        return new RetryScheduled(Detail: error, Values: new ErrorValues
        {
            { "status", system.ErrorStatus?.ToString(CultureInfo.InvariantCulture) },
            { "attempt", system.Attempt?.ToString(CultureInfo.InvariantCulture) },
            { "maxAttempts", system.MaxRetries?.ToString(CultureInfo.InvariantCulture) }
        });
    }

    private static void ParseAssistant(ClaudeAssistantMessage assistant, ClaudeSessionState state, List<AgentEvent> events)
    {
        if (assistant.Message is { } message)
        {
            state.Model = message.Model ?? state.Model;
            if (assistant.ParentToolUseId is null
                && message.Model is { } answered
                && state.TurnSelectedModel is { } chosen
                && ClaudeModelCatalog.IsSubstitute(chosen, answered))
            {
                state.SubstituteModel ??= answered;
            }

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
                state.ApiErrorText = error.Detail;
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
            if (state.RestoredTotalCost is > 0 and var restored && total >= restored - ClaudeTurnModel.CostTolerance)
            {
                state.PreviousModelCosts = null;
                state.PreviousTotalCost = Math.Max(state.PreviousTotalCost, restored);
            }

            if (total > 0)
            {
                state.RestoredTotalCost = null;
            }

            turnCost = Math.Max(0, total - state.PreviousTotalCost);
            state.PreviousTotalCost = Math.Max(state.PreviousTotalCost, total);
        }

        if (ResultUsage(result, state, turnCost) is { } usage)
        {
            events.Add(new UsageReported(usage, new AgentCost(turnCost, totalCost, AgentCostSource.Reported)));
        }

        state.SubstituteModel = null;

        var interrupted = state.InterruptRequested;
        state.InterruptRequested = false;
        var apiErrorText = state.ApiErrorText;
        state.ApiErrorText = null;
        var failed = result.IsError == true && !interrupted;
        var reason = FailureReason(result);
        var alreadyReported = apiErrorText is not null && (reason ?? apiErrorText) == apiErrorText;
        if (failed && !alreadyReported)
        {
            state.ResumeFailureReported = state.ResumePending;
            events.Add(new ErrorRaised(state.ResumePending ? AgentsErrorCodes.ResumeFailed : AgentsErrorCodes.TurnFailed, reason));
        }

        events.Add(new StatusChanged(AgentStatus.Idle, state.ExternalSessionId, null));
        if (failed)
        {
            events.Add(new StatusChanged(AgentStatus.Failed, state.ExternalSessionId, null));
        }
    }

    private static string? FailureReason(ClaudeResultMessage result)
    {
        if (!string.IsNullOrWhiteSpace(result.Result))
        {
            return result.Result;
        }

        return result.Errors is { Count: > 0 } errors ? string.Join('\n', errors) : null;
    }

    private static AgentUsage? ResultUsage(ClaudeResultMessage result, ClaudeSessionState state, double? turnCost)
    {
        if (result.Usage is not { } usage)
        {
            return null;
        }

        var model = ClaudeTurnModel.Of(result, state, turnCost);
        return new AgentUsage(
            model,
            usage.InputTokens ?? 0,
            usage.CacheReadInputTokens ?? 0,
            usage.CacheCreationInputTokens ?? 0,
            usage.OutputTokens ?? 0,
            0,
            usage.CacheCreation?.OneHourInputTokens ?? 0,
            state.ContextTokens,
            model is null ? null : result.ModelUsage?.GetValueOrDefault(model)?.ContextWindow,
            null,
            null,
            null)
        {
            SubstituteModel = state.SubstituteModel
        };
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

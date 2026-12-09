using System.Text.Json;
using Laneforge.Core.Agents.ClaudeCode.Protocol.Stream;
using Laneforge.Core.Agents.Json;

namespace Laneforge.Core.Agents.ClaudeCode;

internal sealed class ClaudeCodeEventParser(ClaudeCodeMedia? media = null)
{
    private readonly ClaudeCodeMedia _media = media ?? new ClaudeCodeMedia();
    private readonly Dictionary<string, ClaudePendingPermission> _pending = new(StringComparer.Ordinal);
    private readonly Lock _pendingLock = new();
    private double _previousTotalCost;
    private string? _model;
    private long? _contextTokens;
    private string? _apiErrorText;

    public string? ExternalSessionId { get; private set; }

    public bool InterruptRequested { get; set; }

    public IReadOnlyList<AgentEvent> Parse(string line)
    {
        if (JsonLine.TryRead(line, ClaudeCodeJsonContext.Default.ClaudeStreamMessage) is not { } message)
        {
            return [];
        }

        if (message.SessionId is { Length: > 0 } sessionId)
        {
            ExternalSessionId = sessionId;
        }

        return message switch
        {
            ClaudeSystemMessage system => ParseSystem(system),
            ClaudeAssistantMessage assistant => ParseAssistant(assistant),
            ClaudeUserMessage user => ClaudeCodeContent.ToolResults(user.Message, user.ToolUseResult, _media),
            ClaudeResultMessage result => ParseResult(result),
            ClaudeControlRequestMessage control => ParseControlRequest(control),
            ClaudeControlCancelMessage { RequestId: { Length: > 0 } requestId } => ParseCancel(requestId),
            _ => []
        };
    }

    public ClaudePendingPermission? TakePending(string requestId)
    {
        lock (_pendingLock)
        {
            return _pending.Remove(requestId, out var pending) ? pending : null;
        }
    }

    private List<AgentEvent> ParseControlRequest(ClaudeControlRequestMessage control)
    {
        if (control is not { RequestId: { Length: > 0 } requestId, Request: { Subtype: "can_use_tool" } request })
        {
            return [];
        }

        var inputRequest = ClaudePermissionMapper.ToRequest(requestId, request);
        lock (_pendingLock)
        {
            _pending[requestId] = new ClaudePendingPermission(
                inputRequest.Kind,
                request.Input.ValueKind == JsonValueKind.Undefined ? default : request.Input.Clone(),
                request.PermissionSuggestions.ValueKind == JsonValueKind.Undefined ? default : request.PermissionSuggestions.Clone());
        }

        return [new AgentEvent(AgentEventKind.InputRequested, RequestId: requestId, InputRequest: inputRequest)];
    }

    private List<AgentEvent> ParseCancel(string requestId) =>
        TakePending(requestId) is null ? [] : [new AgentEvent(AgentEventKind.InputCancelled, RequestId: requestId)];

    private List<AgentEvent> ParseSystem(ClaudeSystemMessage system)
    {
        if (system.Subtype == "init")
        {
            _model = system.Model ?? _model;
            _media.Scanner.Cwd = system.Cwd ?? _media.Scanner.Cwd;
            return [new AgentEvent(AgentEventKind.Status, Status: AgentSessionStatus.Running, ExternalSessionId: ExternalSessionId)];
        }

        return system.Subtype == "api_retry"
            ? [new AgentEvent(AgentEventKind.Retry, Text: RetryText(system))]
            : [];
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

    private List<AgentEvent> ParseAssistant(ClaudeAssistantMessage assistant)
    {
        if (assistant.Message is { } message)
        {
            _model = message.Model ?? _model;
            if (message.Usage is { } usage)
            {
                _contextTokens = ClaudeCodeContent.ContextTokens(usage);
            }
        }

        var events = ClaudeCodeContent.Assistant(assistant.Message, assistant.IsApiError, _media);
        if (assistant.IsApiError && events.LastOrDefault(agentEvent => agentEvent.Kind == AgentEventKind.Error) is { } error)
        {
            _apiErrorText = error.Text;
        }

        return events;
    }

    private List<AgentEvent> ParseResult(ClaudeResultMessage result)
    {
        List<AgentEvent> events = [];

        var totalCost = result.TotalCostUsd;
        double? turnCost = null;
        if (totalCost is { } total)
        {
            turnCost = Math.Max(0, total - _previousTotalCost);
            _previousTotalCost = Math.Max(_previousTotalCost, total);
        }

        events.Add(new AgentEvent(
            AgentEventKind.Usage,
            CostUsd: turnCost,
            TotalCostUsd: totalCost,
            InputTokens: result.Usage?.InputTokens,
            OutputTokens: result.Usage?.OutputTokens,
            Usage: ResultUsage(result),
            CostSource: turnCost is null ? null : CostSource.Reported));

        var interrupted = InterruptRequested;
        InterruptRequested = false;

        var apiErrorText = _apiErrorText;
        _apiErrorText = null;
        var alreadyReported = apiErrorText is not null && (result.Result ?? apiErrorText) == apiErrorText;

        if (result.IsError == true && !interrupted && !alreadyReported)
        {
            events.Add(new AgentEvent(AgentEventKind.Error, Text: result.Result ?? "The turn failed.", IsError: true));
        }

        events.Add(new AgentEvent(AgentEventKind.Status, Status: AgentSessionStatus.Idle, ExternalSessionId: ExternalSessionId));
        return events;
    }

    private AgentUsage? ResultUsage(ClaudeResultMessage result)
    {
        if (result.Usage is not { } usage)
        {
            return null;
        }

        var main = result.ModelUsage?
            .OrderByDescending(entry => entry.Value.CostUsd ?? 0)
            .Select(entry => (Model: entry.Key, entry.Value.ContextWindow))
            .FirstOrDefault();

        return new AgentUsage(
            main?.Model ?? _model,
            usage.InputTokens ?? 0,
            usage.CacheReadInputTokens ?? 0,
            usage.CacheCreationInputTokens ?? 0,
            usage.OutputTokens ?? 0,
            CacheWriteLongTokens: usage.CacheCreation?.OneHourInputTokens ?? 0,
            ContextTokens: _contextTokens,
            ContextWindow: main?.ContextWindow);
    }
}

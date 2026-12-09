using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using Laneforge.Core.Agents.Common;
using Laneforge.Core.Agents.Exceptions;
using Laneforge.Core.Agents.Json;

namespace Laneforge.Core.Agents.Codex;

internal sealed class CodexRun : AgentProcessRun, IInitializableAgentRun
{
    private const int MethodNotFound = -32601;
    private const int NoActiveTurn = -32600;

    private static readonly HashSet<string> UnsupportedApprovalMethods = new(StringComparer.Ordinal)
    {
        "item/permissions/requestApproval",
        "applyPatchApproval",
        "execCommandApproval"
    };

    private readonly CodexOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly string? _instructions;
    private readonly CodexEventParser _parser = new();
    private readonly ConcurrentDictionary<long, TaskCompletionSource<JsonElement>> _pending = new();
    private readonly ConcurrentDictionary<string, JsonElement> _pendingApprovals = new(StringComparer.Ordinal);
    private long _nextRequestId;

    public CodexRun(Process process, CodexOptions options, TimeProvider timeProvider, string? instructions)
        : base(process, options.StopTimeout)
    {
        _options = options;
        _timeProvider = timeProvider;
        _instructions = instructions;
        StartPump();
    }

    public override string? ExternalSessionId => _parser.ThreadId;

    protected override string ExitedWithCodePrefix => "Codex exited with code";

    protected override string NotRunningMessage => "The Codex process is not running.";

    public async Task InitializeAsync(AgentStartRequest request, CancellationToken cancellationToken)
    {
        _parser.Media.Cwd = request.WorkingDirectory;
        try
        {
            await RequestAsync(CodexMessages.Initialize, cancellationToken);
            await WriteLineAsync(CodexMessages.Initialized(), cancellationToken);

            JsonElement result;
            if (request.ResumeSessionId is { Length: > 0 } threadId)
            {
                try
                {
                    result = await RequestAsync(id => CodexMessages.ThreadResume(
                        id,
                        request.WorkingDirectory,
                        request.Mode,
                        threadId,
                        _instructions), cancellationToken);
                }
                catch (InvalidOperationException exception) when (IsActiveWriterConflict(exception))
                {
                    result = await RequestAsync(id => CodexMessages.ThreadFork(
                        id,
                        request.WorkingDirectory,
                        request.Mode,
                        threadId,
                        _instructions), cancellationToken);
                }
            }
            else
            {
                result = await RequestAsync(id => CodexMessages.ThreadStart(
                    id,
                    request.WorkingDirectory,
                    request.Mode,
                    _instructions), cancellationToken);
            }

            var started = JsonLine.TryRead(result, CodexJsonContext.Default.ThreadStartResult);
            _parser.ThreadId = started?.Thread?.Id ?? throw new AgentStartFailedException("Codex did not return a thread id.");
            _parser.Model = started.Model;
        }
        catch (Exception exception) when (exception is InvalidOperationException or IOException or TimeoutException)
        {
            throw new AgentStartFailedException($"Codex app-server did not start: {exception.Message} {StandardErrorTail()}".Trim(), exception);
        }
    }

    public override async Task SendAsync(AgentPrompt prompt, CancellationToken cancellationToken)
    {
        var threadId = _parser.ThreadId ?? throw new InvalidOperationException("The Codex thread is not started.");
        string[] imagePaths = [.. prompt.NativeAttachments.Select(attachment => attachment.FilePath)];
        await RequestAsync(id => CodexMessages.TurnStart(id, threadId, prompt.AgentText, imagePaths), cancellationToken);
    }

    public override async Task InterruptAsync(CancellationToken cancellationToken)
    {
        if (_parser is not { ThreadId: { } threadId, ActiveTurnId: { } turnId } || HasExited)
        {
            return;
        }

        try
        {
            await RequestTurnInterruptAsync(threadId, turnId, cancellationToken);
        }
        catch (CodexRpcException exception) when (exception.Code == NoActiveTurn)
        {
        }
    }

    public override Task RespondAsync(string requestId, PendingInputAnswer answer, CancellationToken cancellationToken)
    {
        if (!_pendingApprovals.TryRemove(requestId, out var codexRequestId))
        {
            throw new InvalidOperationException("Codex already closed this approval request.");
        }

        var decision = answer.Decision switch
        {
            PendingInputDecision.Allow => "accept",
            PendingInputDecision.AllowForSession => "acceptForSession",
            _ => "decline"
        };
        return WriteLineAsync(CodexMessages.ApprovalDecision(codexRequestId, decision), cancellationToken);
    }

    protected override async Task InterruptOnStopAsync(CancellationToken cancellationToken)
    {
        if (_parser is { ThreadId: { } threadId, ActiveTurnId: { } turnId } && !HasExited)
        {
            try
            {
                await RequestTurnInterruptAsync(threadId, turnId, cancellationToken);
            }
            catch (Exception exception) when (exception is InvalidOperationException or OperationCanceledException or TimeoutException)
            {
            }
        }
    }

    protected override void OnPumpCompleted()
    {
        foreach (var pending in _pending.Values)
        {
            pending.TrySetException(new InvalidOperationException("The Codex process exited."));
        }

        _pendingApprovals.Clear();
    }

    protected override async Task HandleLineAsync(string line)
    {
        if (JsonLine.TryRead(line, CodexJsonContext.Default.JsonRpcMessage) is not { } message)
        {
            return;
        }

        if (message is { Method: { } serverMethod, HasId: true })
        {
            await HandleServerRequestAsync(message.Id, serverMethod, message.Params);
        }
        else if (message.Method is { } method)
        {
            foreach (var agentEvent in _parser.Parse(method, message.Params))
            {
                await EmitAsync(agentEvent);
            }
        }
        else if (message.NumericId is { } requestId && _pending.TryGetValue(requestId, out var completion))
        {
            if (message.Error is { } error)
            {
                completion.TrySetException(new CodexRpcException(error.Code, error.Message ?? "Codex returned an error."));
            }
            else
            {
                completion.TrySetResult(message.Result);
            }
        }
    }

    private async Task RequestTurnInterruptAsync(string threadId, string turnId, CancellationToken cancellationToken)
    {
        using var stopTimeout = new CancellationTokenSource(_options.StopTimeout, _timeProvider);
        using var interruptTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, stopTimeout.Token);
        await RequestAsync(id => CodexMessages.TurnInterrupt(id, threadId, turnId), interruptTimeout.Token);
    }

    private async Task<JsonElement> RequestAsync(Func<long, string> createRequest, CancellationToken cancellationToken)
    {
        var id = Interlocked.Increment(ref _nextRequestId);
        var completion = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending[id] = completion;
        try
        {
            await WriteLineAsync(createRequest(id), cancellationToken);
            return await completion.Task.WaitAsync(_options.RequestTimeout, _timeProvider, cancellationToken);
        }
        finally
        {
            _pending.TryRemove(id, out _);
        }
    }

    private async Task HandleServerRequestAsync(JsonElement requestId, string method, JsonElement parameters)
    {
        try
        {
            var inputRequestId = requestId.GetRawText();
            if (CodexApprovalMapper.TryMap(inputRequestId, method, parameters) is { } inputRequest)
            {
                _pendingApprovals[inputRequestId] = requestId.Clone();
                await EmitAsync(new AgentEvent(AgentEventKind.InputRequested, InputRequest: inputRequest));
            }
            else if (UnsupportedApprovalMethods.Contains(method))
            {
                var decision = method is "applyPatchApproval" or "execCommandApproval" ? "denied" : "decline";
                await WriteLineAsync(CodexMessages.ApprovalDecision(requestId, decision), CancellationToken.None);
                await EmitAsync(new AgentEvent(
                    AgentEventKind.Error,
                    Text: $"Codex asked for an unsupported approval ({method}), so it was declined.",
                    IsError: true));
            }
            else
            {
                await WriteLineAsync(
                    CodexMessages.Error(requestId, MethodNotFound, $"Laneforge does not handle '{method}'."),
                    CancellationToken.None);
            }
        }
        catch (InvalidOperationException)
        {
        }
    }

    private static bool IsActiveWriterConflict(InvalidOperationException exception) =>
        exception.Message.Contains("active writer", StringComparison.OrdinalIgnoreCase);
}

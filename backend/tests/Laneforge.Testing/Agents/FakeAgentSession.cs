using System.Threading.Channels;
using Laneforge.Agents.Abstraction.Parts;
using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.PendingInputs;
using Laneforge.Agents.Models.Sessions;

namespace Laneforge.Testing.Agents;

public sealed class FakeAgentSession : IAgentSession
{
    private readonly Channel<AgentEvent> _events = Channel.CreateUnbounded<AgentEvent>(new UnboundedChannelOptions { SingleReader = true });
    private readonly FakeAgentScript _script;
    private readonly List<AgentPrompt> _sent = [];
    private readonly List<PendingInputAnswer> _responses = [];
    private readonly List<FakeModelChange> _modelChanges = [];
    private readonly HashSet<string> _closedRequests = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Exception> _responseFailures = new(StringComparer.Ordinal);
    private Exception? _sendFailure;
    private Exception? _stopFailure;
    private int _completed;

    public FakeAgentSession(string? externalSessionId)
        : this(externalSessionId, FakeAgentScript.Empty)
    {
    }

    public FakeAgentSession(string? externalSessionId, FakeAgentScript script)
    {
        ExternalSessionId = externalSessionId;
        _script = script;
    }

    public IReadOnlyList<AgentPrompt> Sent => _sent;
    public IReadOnlyList<PendingInputAnswer> Responses => _responses;
    public IReadOnlyList<FakeModelChange> ModelChanges => _modelChanges;
    public bool Interrupted { get; private set; }
    public bool Stopped { get; private set; }
    public string? ExternalSessionId { get; }

    public FakeAgentSession FailNextSend(Exception exception)
    {
        _sendFailure = exception;
        return this;
    }

    public FakeAgentSession FailResponse(string requestId, Exception exception)
    {
        lock (_responses)
        {
            _responseFailures[requestId] = exception;
        }

        return this;
    }

    public FakeAgentSession FailNextStop(Exception exception)
    {
        _stopFailure = exception;
        return this;
    }

    public ValueTask EmitAsync(AgentEvent agentEvent) => _events.Writer.WriteAsync(agentEvent);

    public void Complete(AgentStatus finalStatus = AgentStatus.Stopped)
    {
        if (Interlocked.Exchange(ref _completed, 1) == 1)
        {
            return;
        }

        _events.Writer.TryWrite(new StatusChanged(finalStatus, ExternalSessionId, null));
        _events.Writer.TryComplete();
    }

    public IAsyncEnumerable<AgentEvent> Events(CancellationToken cancellationToken) => _events.Reader.ReadAllAsync(cancellationToken);

    public async Task<SentPrompt> SendAsync(AgentPrompt prompt, CancellationToken cancellationToken)
    {
        lock (_sent)
        {
            _sent.Add(prompt);
        }

        if (Interlocked.Exchange(ref _sendFailure, null) is { } failure)
        {
            throw failure;
        }

        List<DeliveredAttachment> delivered = [.. prompt.Attachments.Select(attachment =>
            new DeliveredAttachment(attachment.Id, attachment.Name, attachment.MediaType, attachment.Size, AttachmentDelivery.Path))];
        foreach (var agentEvent in _script.NextTurn())
        {
            await _events.Writer.WriteAsync(agentEvent, cancellationToken);
        }

        return new SentPrompt(delivered);
    }

    public Task RespondAsync(string requestId, PendingInputAnswer answer, CancellationToken cancellationToken)
    {
        lock (_responses)
        {
            if (_responseFailures.Remove(requestId, out var failure))
            {
                throw failure;
            }

            if (!_closedRequests.Add(requestId))
            {
                throw new InputAlreadyClosedException(requestId);
            }

            _responses.Add(answer);
        }

        return Task.CompletedTask;
    }

    public Task ChangeModelAsync(string? model, string? effort, CancellationToken cancellationToken)
    {
        lock (_modelChanges)
        {
            _modelChanges.Add(new FakeModelChange(model, effort));
        }

        return Task.CompletedTask;
    }

    public Task InterruptAsync(CancellationToken cancellationToken)
    {
        Interrupted = true;
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        if (Interlocked.Exchange(ref _stopFailure, null) is { } failure)
        {
            return Task.FromException(failure);
        }

        Stopped = true;
        Complete();
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        _events.Writer.TryComplete();
        return ValueTask.CompletedTask;
    }
}

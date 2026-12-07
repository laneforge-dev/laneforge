using System.Text.Json;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Contracts.Features.PendingInputs.Models;
using Laneforge.Host.Features.Events.Services;
using Laneforge.Host.Features.PendingInputs.Exceptions;
using Laneforge.Host.Features.PendingInputs.Extensions;
using Laneforge.Host.Features.PendingInputs.Models;

namespace Laneforge.Host.Features.PendingInputs.Services;

[SingletonService]
internal sealed class PendingInputStore(ServerEventBroadcaster broadcaster, TimeProvider timeProvider)
{
    private const int RecentResolutions = 1024;

    private readonly Dictionary<Guid, PendingInputEntry> _open = new();
    private readonly Dictionary<Guid, Task<PendingInputAnswer?>> _completed = new();
    private readonly Queue<Guid> _completionOrder = new();
    private readonly Lock _lock = new();

    public PendingInputContract Register(Guid sessionId, PendingInputSource source, PendingInputRequest request)
    {
        var entry = new PendingInputEntry(Guid.NewGuid(), sessionId, source, request, timeProvider.GetUtcNow());
        lock (_lock)
        {
            _open.Add(entry.Id, entry);
            var contract = entry.ToContract();
            Publish(contract);
            return contract;
        }
    }

    public IReadOnlyList<PendingInputContract> ListOpen()
    {
        lock (_lock)
        {
            return [.. _open.Values.OrderBy(entry => entry.CreatedAt).Select(entry => entry.ToContract())];
        }
    }

    public IReadOnlyList<PendingInputEntry> OpenFor(Guid sessionId)
    {
        lock (_lock)
        {
            return [.. _open.Values.Where(entry => entry.SessionId == sessionId).OrderBy(entry => entry.CreatedAt)];
        }
    }

    public PendingInputEntry Get(Guid id)
    {
        lock (_lock)
        {
            if (_open.TryGetValue(id, out var entry))
            {
                return entry;
            }

            throw _completed.ContainsKey(id) ? new PendingInputResolvedException(id) : new PendingInputNotFoundException(id);
        }
    }

    public Task<PendingInputAnswer?>? FindAnswer(Guid id)
    {
        lock (_lock)
        {
            return _open.TryGetValue(id, out var entry) ? entry.Answer.Task : _completed.GetValueOrDefault(id);
        }
    }

    public async Task<PendingInputAnswer?> WaitForAnswerAsync(Guid id, CancellationToken cancellationToken) =>
        FindAnswer(id) is { } answer ? await answer.WaitAsync(cancellationToken) : null;

    public PendingInputContract Answer(Guid id, PendingInputAnswer answer, Action<PendingInputEntry> persist)
    {
        lock (_lock)
        {
            var entry = Get(id);
            return Complete(entry, PendingInputStatus.Answered, answer, persist);
        }
    }

    public bool TryAnswer(Guid id, PendingInputAnswer answer, Action<PendingInputEntry> persist)
    {
        lock (_lock)
        {
            if (!_open.TryGetValue(id, out var entry))
            {
                return false;
            }

            Complete(entry, PendingInputStatus.Answered, answer, persist);
            return true;
        }
    }

    public PendingInputContract Dismiss(Guid id, Action<PendingInputEntry> persist)
    {
        lock (_lock)
        {
            var entry = Get(id);
            if (entry.Request.Kind is not (PendingInputKind.Idle or PendingInputKind.Elicitation))
            {
                throw new PendingInputNotDismissableException(id);
            }

            return Complete(entry, PendingInputStatus.Dismissed, null, persist);
        }
    }

    public bool Resolve(Guid id, PendingInputStatus status, Action<PendingInputEntry> persist)
    {
        lock (_lock)
        {
            if (!_open.TryGetValue(id, out var entry))
            {
                return false;
            }

            Complete(entry, status, null, persist);
            return true;
        }
    }

    public void ResolveAll(
        Guid sessionId,
        PendingInputStatus status,
        Func<PendingInputKind, bool>? kinds,
        Action<PendingInputEntry> persist)
    {
        lock (_lock)
        {
            foreach (var entry in OpenFor(sessionId).Where(entry => kinds?.Invoke(entry.Request.Kind) ?? true))
            {
                Complete(entry, status, null, persist);
            }
        }
    }

    private PendingInputContract Complete(
        PendingInputEntry entry,
        PendingInputStatus status,
        PendingInputAnswer? answer,
        Action<PendingInputEntry> persist)
    {
        _open.Remove(entry.Id);
        entry.Status = status;
        entry.ResolvedAt = timeProvider.GetUtcNow();
        entry.Decision = answer?.Decision;
        entry.Answer.SetResult(answer);
        persist(entry);
        _completed.Add(entry.Id, entry.Answer.Task);
        _completionOrder.Enqueue(entry.Id);
        if (_completionOrder.Count > RecentResolutions)
        {
            _completed.Remove(_completionOrder.Dequeue());
        }

        var contract = entry.ToContract();
        Publish(contract);
        return contract;
    }

    private void Publish(PendingInputContract input) =>
        broadcaster.Publish(
            ServerEventTypes.PendingInputUpdated,
            JsonSerializer.Serialize(input, LaneforgeJsonContext.Default.PendingInputContract));
}

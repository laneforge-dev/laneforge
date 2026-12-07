using Laneforge.Contracts.Features.PendingInputs.Models;
using Laneforge.Host.Features.PendingInputs.Exceptions;
using Laneforge.Host.Features.PendingInputs.Extensions;
using Laneforge.Host.Features.PendingInputs.Models;

namespace Laneforge.Host.Features.PendingInputs.Services;

[SingletonService]
internal sealed class PendingInputStore(TimeProvider timeProvider)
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
            return entry.ToContract();
        }
    }

    public bool IsOpen(Guid id)
    {
        lock (_lock)
        {
            return _open.ContainsKey(id);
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

    public PendingInputEntry Answer(Guid id, PendingInputAnswer answer)
    {
        lock (_lock)
        {
            return Complete(Get(id), PendingInputStatus.Answered, answer);
        }
    }

    public PendingInputEntry? TryAnswer(Guid id, PendingInputAnswer answer)
    {
        lock (_lock)
        {
            return _open.TryGetValue(id, out var entry) ? Complete(entry, PendingInputStatus.Answered, answer) : null;
        }
    }

    public PendingInputEntry Dismiss(Guid id)
    {
        lock (_lock)
        {
            var entry = Get(id);
            if (entry.Request.Kind is not (PendingInputKind.Idle or PendingInputKind.Elicitation))
            {
                throw new PendingInputNotDismissableException(id);
            }

            return Complete(entry, PendingInputStatus.Dismissed, null);
        }
    }

    public PendingInputEntry? Resolve(Guid id, PendingInputStatus status)
    {
        lock (_lock)
        {
            return _open.TryGetValue(id, out var entry) ? Complete(entry, status, null) : null;
        }
    }

    public IReadOnlyList<PendingInputEntry> ResolveAll(Guid sessionId, PendingInputStatus status, Func<PendingInputKind, bool>? kinds)
    {
        lock (_lock)
        {
            return
            [
                .. OpenFor(sessionId)
                    .Where(entry => kinds?.Invoke(entry.Request.Kind) ?? true)
                    .Select(entry => Complete(entry, status, null))
            ];
        }
    }

    private PendingInputEntry Complete(PendingInputEntry entry, PendingInputStatus status, PendingInputAnswer? answer)
    {
        _open.Remove(entry.Id);
        entry.Status = status;
        entry.ResolvedAt = timeProvider.GetUtcNow();
        entry.Decision = answer?.Decision;
        entry.Answer.SetResult(answer);
        _completed.Add(entry.Id, entry.Answer.Task);
        _completionOrder.Enqueue(entry.Id);
        if (_completionOrder.Count > RecentResolutions)
        {
            _completed.Remove(_completionOrder.Dequeue());
        }

        return entry;
    }
}

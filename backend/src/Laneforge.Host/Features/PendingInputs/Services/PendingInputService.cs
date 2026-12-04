using System.Text.Json;
using Laneforge.Core.Store.Exceptions;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Contracts.Features.PendingInputs.Models;
using Laneforge.Host.Features.Events.Services;
using Laneforge.Host.Features.PendingInputs.Exceptions;
using Laneforge.Host.Features.PendingInputs.Extensions;
using Laneforge.Host.Features.PendingInputs.Models;

namespace Laneforge.Host.Features.PendingInputs.Services;

[SingletonService]
internal sealed partial class PendingInputService(
    ServerEventBroadcaster broadcaster,
    ILaneforgeDatabase database,
    TimeProvider timeProvider,
    ILogger<PendingInputService> logger)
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

    public async Task<IReadOnlyList<PendingInputContract>> ListResolvedAsync(int limit, CancellationToken cancellationToken) =>
    [
        .. (await database.ResolvedPendingInputs.NewestResolved(limit).ToListAsync(cancellationToken))
            .Select(input => input.ToContract())
    ];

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

    public PendingInputContract Answer(Guid id, PendingInputAnswer answer)
    {
        lock (_lock)
        {
            var entry = Get(id);
            return Complete(entry, PendingInputStatus.Answered, answer);
        }
    }

    public bool TryAnswer(Guid id, PendingInputAnswer answer)
    {
        lock (_lock)
        {
            if (!_open.TryGetValue(id, out var entry))
            {
                return false;
            }

            Complete(entry, PendingInputStatus.Answered, answer);
            return true;
        }
    }

    public PendingInputContract Dismiss(Guid id)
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

    public async Task<PendingInputAnswer?> WaitForAnswerAsync(Guid id, TimeSpan? timeout, CancellationToken cancellationToken)
    {
        Task<PendingInputAnswer?>? answer;
        lock (_lock)
        {
            answer = _open.TryGetValue(id, out var entry) ? entry.Answer.Task : _completed.GetValueOrDefault(id);
        }

        if (answer is null)
        {
            return null;
        }

        try
        {
            return timeout is { } limit
                ? await answer.WaitAsync(limit, timeProvider, cancellationToken)
                : await answer.WaitAsync(cancellationToken);
        }
        catch (TimeoutException)
        {
            Resolve(id, PendingInputStatus.Expired);
            return await answer;
        }
    }

    public bool Resolve(Guid id, PendingInputStatus status)
    {
        lock (_lock)
        {
            if (!_open.TryGetValue(id, out var entry))
            {
                return false;
            }

            Complete(entry, status, null);
            return true;
        }
    }

    public void ResolveAll(Guid sessionId, PendingInputStatus status, Func<PendingInputKind, bool>? kinds = null)
    {
        lock (_lock)
        {
            foreach (var entry in OpenFor(sessionId).Where(entry => kinds?.Invoke(entry.Request.Kind) ?? true))
            {
                Complete(entry, status, null);
            }
        }
    }

    private PendingInputContract Complete(PendingInputEntry entry, PendingInputStatus status, PendingInputAnswer? answer)
    {
        _open.Remove(entry.Id);
        entry.Status = status;
        entry.ResolvedAt = timeProvider.GetUtcNow();
        entry.Decision = answer?.Decision;
        entry.Answer.SetResult(answer);
        Persist(entry);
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

    private void Persist(PendingInputEntry entry)
    {
        try
        {
            database.ResolvedPendingInputs.Add(entry.ToResolved());
            database.SaveChangesAsync(CancellationToken.None).GetAwaiter().GetResult();
        }
        catch (Exception exception) when (exception is StoreException or StoreConflictException)
        {
            LogPersistFailed(entry.Id, exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Storing resolved pending input {PendingInputId} failed")]
    private partial void LogPersistFailed(Guid pendingInputId, Exception exception);

    private void Publish(PendingInputContract input) =>
        broadcaster.Publish(
            ServerEventTypes.PendingInputUpdated,
            JsonSerializer.Serialize(input, LaneforgeJsonContext.Default.PendingInputContract));
}

using Laneforge.Core.Store.Exceptions;
using Laneforge.Contracts.Features.PendingInputs.Models;
using Laneforge.Host.Features.PendingInputs.Extensions;
using Laneforge.Host.Features.PendingInputs.Models;

namespace Laneforge.Host.Features.PendingInputs.Services;

[ScopedService]
internal sealed partial class PendingInputService(
    PendingInputStore store,
    ILaneforgeDatabase database,
    TimeProvider timeProvider,
    ILogger<PendingInputService> logger)
{
    public PendingInputContract Register(Guid sessionId, PendingInputSource source, PendingInputRequest request) =>
        store.Register(sessionId, source, request);

    public IReadOnlyList<PendingInputContract> ListOpen() => store.ListOpen();

    public async Task<IReadOnlyList<PendingInputContract>> ListResolvedAsync(int limit, CancellationToken cancellationToken) =>
    [
        .. (await database.ResolvedPendingInputs.NewestResolved(limit).ToListAsync(cancellationToken))
            .Select(input => input.ToContract())
    ];

    public IReadOnlyList<PendingInputEntry> OpenFor(Guid sessionId) => store.OpenFor(sessionId);

    public PendingInputEntry Get(Guid id) => store.Get(id);

    public PendingInputContract Answer(Guid id, PendingInputAnswer answer) => store.Answer(id, answer, Persist);

    public bool TryAnswer(Guid id, PendingInputAnswer answer) => store.TryAnswer(id, answer, Persist);

    public PendingInputContract Dismiss(Guid id) => store.Dismiss(id, Persist);

    public async Task<PendingInputAnswer?> WaitForAnswerAsync(Guid id, TimeSpan? timeout, CancellationToken cancellationToken)
    {
        if (store.FindAnswer(id) is not { } answer)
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

    public bool Resolve(Guid id, PendingInputStatus status) => store.Resolve(id, status, Persist);

    public void ResolveAll(Guid sessionId, PendingInputStatus status, Func<PendingInputKind, bool>? kinds = null) =>
        store.ResolveAll(sessionId, status, kinds, Persist);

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
}

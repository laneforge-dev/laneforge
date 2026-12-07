using Laneforge.Core.Store.Exceptions;
using Laneforge.Contracts.Features.PendingInputs.Models;
using Laneforge.Host.Features.PendingInputs.Events;
using Laneforge.Host.Features.PendingInputs.Extensions;
using Laneforge.Host.Features.PendingInputs.Models;

namespace Laneforge.Host.Features.PendingInputs.Services;

[ScopedService]
internal sealed partial class PendingInputService(
    PendingInputStore store,
    ILaneforgeDatabase database,
    IEventCollection events,
    TimeProvider timeProvider,
    ILogger<PendingInputService> logger)
{
    public async Task<PendingInputContract> RegisterAsync(Guid sessionId, PendingInputSource source, PendingInputRequest request)
    {
        var input = store.Register(sessionId, source, request);
        events.AddEvent(new PendingInputChanged(input));
        await database.SaveChangesAsync(CancellationToken.None);
        return input;
    }

    public IReadOnlyList<PendingInputContract> ListOpen() => store.ListOpen();

    public async Task<IReadOnlyList<PendingInputContract>> ListResolvedAsync(int limit, CancellationToken cancellationToken) =>
    [
        .. (await database.ResolvedPendingInputs.NewestResolved(limit).ToListAsync(cancellationToken))
            .Select(input => input.ToContract())
    ];

    public IReadOnlyList<PendingInputEntry> OpenFor(Guid sessionId) => store.OpenFor(sessionId);

    public PendingInputEntry Get(Guid id) => store.Get(id);

    public async Task<PendingInputContract> AnswerAsync(Guid id, PendingInputAnswer answer)
    {
        var entry = store.Answer(id, answer);
        await SaveResolvedAsync([entry]);
        return entry.ToContract();
    }

    public async Task<bool> TryAnswerAsync(Guid id, PendingInputAnswer answer) =>
        await SaveResolvedAsync(store.TryAnswer(id, answer));

    public async Task<PendingInputContract> DismissAsync(Guid id)
    {
        var entry = store.Dismiss(id);
        await SaveResolvedAsync([entry]);
        return entry.ToContract();
    }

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
            await ResolveAsync(id, PendingInputStatus.Expired);
            return await answer;
        }
    }

    public async Task<bool> ResolveAsync(Guid id, PendingInputStatus status) =>
        await SaveResolvedAsync(store.Resolve(id, status));

    public async Task ResolveAllAsync(Guid sessionId, PendingInputStatus status, Func<PendingInputKind, bool>? kinds = null) =>
        await SaveResolvedAsync(store.ResolveAll(sessionId, status, kinds));

    private Task<bool> SaveResolvedAsync(PendingInputEntry? entry) =>
        entry is null ? Task.FromResult(false) : SaveResolvedAsync([entry]);

    private async Task<bool> SaveResolvedAsync(IReadOnlyList<PendingInputEntry> entries)
    {
        if (entries.Count == 0)
        {
            return false;
        }

        foreach (var entry in entries)
        {
            database.ResolvedPendingInputs.Add(entry.ToResolved());
        }

        try
        {
            await database.SaveChangesAsync(CancellationToken.None);
        }
        catch (Exception exception) when (exception is StoreException or StoreConflictException)
        {
            LogPersistFailed(entries[0].Id, exception);
        }

        foreach (var entry in entries)
        {
            events.AddEvent(new PendingInputChanged(entry.ToContract()));
        }

        await database.SaveChangesAsync(CancellationToken.None);
        return true;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Storing resolved pending input {PendingInputId} failed")]
    private partial void LogPersistFailed(Guid pendingInputId, Exception exception);
}

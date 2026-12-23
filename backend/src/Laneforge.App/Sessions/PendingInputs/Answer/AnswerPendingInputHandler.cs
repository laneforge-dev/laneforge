using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.PendingInputs;
using Laneforge.Agents.Models.Sessions;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Mappers;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Sessions.Events;
using Laneforge.App.Sessions.Exceptions;
using Laneforge.App.Sessions.PendingInputs.Persistence;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.PendingInputs.Answer;

internal sealed partial class AnswerPendingInputHandler(
    ILaneforgeStore store,
    IUnitOfWorkFactory unitOfWork,
    PendingInputCoordinator pendingInputs,
    LiveSessions liveSessions,
    IRuntimeLocks locks,
    AgentEventApplier applier,
    TimeProvider time,
    ILogger<AnswerPendingInputHandler> logger) : ICommandHandler<AnswerPendingInputCommand, PendingInputContract>
{
    public async ValueTask<PendingInputContract> Handle(AnswerPendingInputCommand command, CancellationToken cancellationToken)
    {
        var entry = pendingInputs.Find(command.PendingInputId);
        if (entry is null)
        {
            throw await store.ResolvedPendingInputs.ContainsAsync(command.PendingInputId, cancellationToken)
                ? new PendingInputResolvedException(command.PendingInputId)
                : new PendingInputNotFoundException(command.PendingInputId);
        }

        var answer = new PendingInputAnswer(
            Mapper.Map(command.Decision),
            command.Message,
            command.PlanMode,
            command.Answers);
        await AnswerAsync(entry, answer, cancellationToken);
        if (answer.Decision == PendingInputDecision.AllowForSession)
        {
            await AllowCoveredAsync(entry, cancellationToken);
        }

        return Mapper.Map(Mapper.MapResolved(entry, PendingInputStatusContract.Answered, answer, time.GetUtcNow()));
    }

    private async Task AllowCoveredAsync(PendingInputEntry granted, CancellationToken cancellationToken)
    {
        var allow = new PendingInputAnswer(PendingInputDecision.Allow, null, null, new Dictionary<string, string>(StringComparer.Ordinal));
        foreach (var covered in pendingInputs.CoveredBySessionGrant(granted))
        {
            try
            {
                await AnswerAsync(covered, allow, cancellationToken);
            }
            catch (PendingInputResolvedException)
            {
            }
            catch (LaneforgeException exception)
            {
                LogAllowCoveredFailed(covered.Id, exception);
            }
        }
    }

    private async Task AnswerAsync(PendingInputEntry entry, PendingInputAnswer answer, CancellationToken cancellationToken)
    {
        if (entry.Source == PendingInputSourceContract.Managed)
        {
            await AnswerManagedAsync(entry, answer, cancellationToken);
            return;
        }

        await using var work = unitOfWork.Begin();
        if (!pendingInputs.Resolve(work, entry.Id, PendingInputStatusContract.Answered, answer))
        {
            throw new PendingInputResolvedException(entry.Id);
        }

        await work.CommitAsync(cancellationToken);
    }

    private async Task AnswerManagedAsync(PendingInputEntry entry, PendingInputAnswer answer, CancellationToken cancellationToken)
    {
        if (liveSessions.Find(entry.SessionId) is not { } live)
        {
            throw new PendingInputResolvedException(entry.Id);
        }

        try
        {
            await live.Session.RespondAsync(entry.Request.RequestId, answer, cancellationToken);
        }
        catch (InputAlreadyClosedException)
        {
            throw new PendingInputResolvedException(entry.Id);
        }

        using var writeLease = await locks.AcquireAsync(new SessionWriteLock(entry.SessionId), cancellationToken);
        await using var work = unitOfWork.Begin();
        var session = await work.Store.AgentSessions.GetRequiredAsync(entry.SessionId, cancellationToken);
        live.TakeInput(entry.Request.RequestId);
        pendingInputs.Resolve(work, entry.Id, PendingInputStatusContract.Answered, answer);
        List<AgentEvent> events = [new InputClosed(entry.Request.RequestId, PendingInputStatus.Answered, PendingInputResolution.Of(entry.Request, answer))];
        if (entry.Request.Kind == PendingInputKind.Plan && answer.Decision != PendingInputDecision.Deny)
        {
            var mode = answer.PlanMode ?? AgentModes.AcceptEdits;
            live.Mode = mode;
            events.Add(new ModeChanged(mode));
        }

        await applier.ApplyAsync(work, session, events, null, publishEach: true, cancellationToken);
        await work.CommitAsync(cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Allowing pending input {PendingInputId} through a session grant failed; it stays open")]
    private partial void LogAllowCoveredFailed(Guid pendingInputId, Exception exception);
}

using Laneforge.Agents.Models.Hooks;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Sessions.Mapping;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Sessions.PendingInputs;
using Laneforge.Common.Runtime;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Live.Hooks;

[ScopedService]
internal sealed class PendingInputHooks(
    IUnitOfWorkFactory unitOfWork,
    PendingInputs inputs,
    PendingInputCoordinator coordinator,
    IOptions<LiveOptions> options)
{
    public async Task<AgentHookResult> AskAsync(AgentSessionRecord session, InputRequestedHookRequest request, CancellationToken cancellationToken)
    {
        var existing = inputs.FindSame(session.Id, request.InputFingerprint);
        var id = existing?.Id ?? Guid.NewGuid();
        var waiting = inputs.WaitAsync(id, options.Value.PendingInputTimeout, cancellationToken);
        if (existing is not null && inputs.Find(id) is null)
        {
            inputs.StopWaiting(id);
            return DefaultHookResult.Instance;
        }

        if (existing is null)
        {
            try
            {
                await OpenAsync(id, session, request, cancellationToken);
            }
            catch
            {
                inputs.StopWaiting(id);
                throw;
            }
        }

        PendingWait<Agents.Models.PendingInputs.PendingInputAnswer> wait;
        try
        {
            wait = await waiting;
        }
        catch (OperationCanceledException)
        {
            wait = new PendingWait<Agents.Models.PendingInputs.PendingInputAnswer>(PendingWaitOutcome.Cancelled, null);
        }

        switch (wait.Outcome)
        {
            case PendingWaitOutcome.Resolved when wait.Result is { } answer:
                return new AnswerHookResult(answer, null);
            case PendingWaitOutcome.TimedOut:
                await ResolveAsync(id, PendingInputStatusContract.Expired, CancellationToken.None);
                return DefaultHookResult.Instance;
            case PendingWaitOutcome.Cancelled:
                await ResolveAsync(id, PendingInputStatusContract.Cancelled, CancellationToken.None);
                return DefaultHookResult.Instance;
            default:
                return DefaultHookResult.Instance;
        }
    }

    public async Task<AgentHookResult> NoticeAsync(AgentSessionRecord session, NoticeOpenedHookRequest notice, CancellationToken cancellationToken)
    {
        await using var work = unitOfWork.Begin();
        coordinator.Open(work, session, PendingInputSourceContract.Hook, notice.Request, notice.Request.RequestId);
        await work.CommitAsync(cancellationToken);
        return DefaultHookResult.Instance;
    }

    public async Task<AgentHookResult> CloseNoticeAsync(AgentSessionRecord session, NoticeClosedHookRequest notice, CancellationToken cancellationToken)
    {
        await using var work = unitOfWork.Begin();
        foreach (var entry in coordinator.OpenFor(session.Id, PendingInputSourceContract.Hook))
        {
            if (string.Equals(entry.Request.RequestId, notice.NoticeId, StringComparison.Ordinal))
            {
                coordinator.Resolve(work, entry.Id, PendingInputStatusContract.AnsweredElsewhere, null);
            }
        }

        await work.CommitAsync(cancellationToken);
        return DefaultHookResult.Instance;
    }

    public async Task<AgentHookResult> CloseToolAsync(AgentSessionRecord session, ToolResolvedHookRequest tool, CancellationToken cancellationToken)
    {
        await using var work = unitOfWork.Begin();
        coordinator.ResolveMatching(work, session.Id, tool.ToolUseId, tool.InputFingerprint, PendingInputStatusContract.AnsweredElsewhere);
        await work.CommitAsync(cancellationToken);
        return DefaultHookResult.Instance;
    }

    public async Task<AgentHookResult> CloseAllAsync(AgentSessionRecord session, InputsClosedHookRequest closed, CancellationToken cancellationToken)
    {
        await using var work = unitOfWork.Begin();
        coordinator.ResolveAll(work, session.Id, PendingInputSourceContract.Hook, PendingInputStatusMapping.From(closed.Status));
        await work.CommitAsync(cancellationToken);
        return DefaultHookResult.Instance;
    }

    private async Task OpenAsync(Guid id, AgentSessionRecord session, InputRequestedHookRequest request, CancellationToken cancellationToken)
    {
        await using var work = unitOfWork.Begin();
        coordinator.Open(work, id, session, PendingInputSourceContract.Hook, request.Request, request.InputFingerprint);
        await work.CommitAsync(cancellationToken);
    }

    private async Task ResolveAsync(Guid id, PendingInputStatusContract status, CancellationToken cancellationToken)
    {
        await using var work = unitOfWork.Begin();
        if (coordinator.Resolve(work, id, status, null))
        {
            await work.CommitAsync(cancellationToken);
        }
    }
}

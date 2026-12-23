using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Attachments;
using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.PendingInputs;
using Laneforge.Agents.Models.Sessions;
using Laneforge.App.Abstraction.AgentCatalog;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Attachments;
using Laneforge.App.Live.Channels;
using Laneforge.App.Live.Messages;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Sessions.Events;
using Laneforge.App.Sessions.Exceptions;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Sessions.PendingInputs;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.App.Settings;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.Send;

internal sealed class SendMessageHandler(
    ILaneforgeStore store,
    IUnitOfWorkFactory unitOfWork,
    IAgentFactory agents,
    IAgentAvailability availability,
    ISettings<AgentsSettings> agentSettings,
    AttachmentStore attachments,
    IRuntimeLocks locks,
    LiveSessions liveSessions,
    LiveChannels channels,
    LiveMessageQueue queue,
    PendingInputCoordinator pendingInputs,
    AgentEventApplier applier,
    SessionStarter starter,
    PromptSender prompts,
    SessionViews views,
    TimeProvider time) : ICommandHandler<SendMessageCommand, AgentSessionContract>
{
    public async ValueTask<AgentSessionContract> Handle(SendMessageCommand command, CancellationToken cancellationToken)
    {
        var session = await store.AgentSessions.GetRequiredAsync(command.SessionId, cancellationToken);
        await availability.EnsureReadyAsync(session.AgentId, cancellationToken);
        if (session.Kind == AgentSessionKindContract.Observed)
        {
            await SendObservedAsync(session, command.Prompt, command.AttachmentIds, cancellationToken);
        }
        else
        {
            using var lifecycle = await locks.AcquireAsync(new SessionLifecycleLock(session.Id), cancellationToken);
            await SendManagedAsync(session.Id, command.Prompt, command.AttachmentIds, command.Purpose, cancellationToken);
        }

        return await views.ToContractAsync(await store.AgentSessions.GetRequiredAsync(session.Id, cancellationToken), cancellationToken);
    }

    private async Task SendObservedAsync(AgentSessionRecord session, string text, IReadOnlyList<Guid> attachmentIds, CancellationToken cancellationToken)
    {
        if (session.ExternalSessionId is not { } externalId)
        {
            throw new SessionNotManagedException(session.Id);
        }

        var agent = agents.Get(session.AgentId);
        if (agent.Descriptor.LiveMode == AgentLiveMode.Shared)
        {
            IReadOnlyList<AgentAttachment> committed;
            await using (var work = unitOfWork.Begin())
            {
                committed = await attachments.CommitAsync(work, session.Id, attachmentIds, cancellationToken);
                await work.CommitAsync(cancellationToken);
            }

            await agent.LiveSessions.DeliverAsync(externalId, new QueuedMessage(Guid.NewGuid(), text, committed, time.GetUtcNow()), agentSettings.Current.For(session.AgentId), cancellationToken);
            return;
        }

        var key = new LiveChannelKey(session.AgentId, externalId);
        if (!channels.IsConnected(key))
        {
            throw new SessionNotManagedException(session.Id);
        }

        await using (var work = unitOfWork.Begin())
        {
            await queue.EnqueueAsync(work, session, text, attachmentIds, cancellationToken);
            await work.CommitAsync(cancellationToken);
        }

        channels.Notify(key);
    }

    private async Task SendManagedAsync(Guid sessionId, string text, IReadOnlyList<Guid> attachmentIds, AgentRunPurposeContract? purpose, CancellationToken cancellationToken)
    {
        await RecordPurposeAsync(sessionId, purpose, cancellationToken);
        var session = await store.AgentSessions.GetRequiredAsync(sessionId, cancellationToken);
        IReadOnlyList<AgentAttachment> committed;
        await using (var work = unitOfWork.Begin())
        {
            committed = await attachments.CommitAsync(work, session.Id, attachmentIds, cancellationToken);
            await work.CommitAsync(cancellationToken);
        }

        var live = liveSessions.Find(session.Id);
        if (live is { IsEnding: false } && await DenyOpenInputsAsync(live, text, cancellationToken))
        {
            return;
        }

        var prompt = new AgentPrompt(text, committed);
        if (live is { IsEnding: false } && (live.Mode == (session.Mode ?? AgentModes.Default) || session.Status == AgentSessionStatusContract.Running))
        {
            await live.ApplyModelAsync(session.Model, session.Effort, cancellationToken);
            await prompts.SendAsync(live, prompt, AgentSessionStatusContract.Idle, replaceOnFailure: false, cancellationToken);
            return;
        }

        if (live is not null)
        {
            await starter.ReplaceAsync(live, cancellationToken);
            session = await store.AgentSessions.GetRequiredAsync(sessionId, cancellationToken);
        }

        if (session.ExternalSessionId is null && session.Status != AgentSessionStatusContract.Idle)
        {
            throw new SessionNotResumableException(session.Id);
        }

        var agent = agents.Get(session.AgentId);
        if (agent.Descriptor.LiveMode == AgentLiveMode.Exclusive
            && session.ExternalSessionId is { } externalId
            && await agent.LiveSessions.IsHeldAsync(externalId, agentSettings.Current.For(session.AgentId), cancellationToken))
        {
            throw new SessionActiveException(session.Id);
        }

        var relaunched = await starter.LaunchAsync(session, session.ExternalSessionId, cancellationToken);
        await prompts.SendAsync(relaunched, prompt, AgentSessionStatusContract.Failed, replaceOnFailure: true, cancellationToken);
    }

    private async Task RecordPurposeAsync(Guid sessionId, AgentRunPurposeContract? purpose, CancellationToken cancellationToken)
    {
        using var writeLease = await locks.AcquireAsync(new SessionWriteLock(sessionId), cancellationToken);
        await using var work = unitOfWork.Begin();
        var session = await work.Store.AgentSessions.GetRequiredAsync(sessionId, cancellationToken);
        if (session.RunPurpose == purpose)
        {
            return;
        }

        session.RunPurpose = purpose;
        session.Revision++;
        work.Store.AgentSessions.Update(session);
        work.Events.Publish(new AgentSessionChanged(session.Id, await views.ToContractAsync(session, cancellationToken)));
        await work.CommitAsync(cancellationToken);
    }

    private async Task<bool> DenyOpenInputsAsync(LiveSession live, string text, CancellationToken cancellationToken)
    {
        var open = pendingInputs.OpenFor(live.SessionId, PendingInputSourceContract.Managed);
        if (open.Count == 0)
        {
            return false;
        }

        var answer = new PendingInputAnswer(PendingInputDecision.Deny, text, null, new Dictionary<string, string>(StringComparer.Ordinal));
        var denied = new List<PendingInputEntry>(open.Count);
        foreach (var entry in open)
        {
            try
            {
                await live.Session.RespondAsync(entry.Request.RequestId, answer, cancellationToken);
                denied.Add(entry);
            }
            catch (InputAlreadyClosedException)
            {
            }
        }

        if (denied.Count == 0)
        {
            return false;
        }

        using var writeLease = await locks.AcquireAsync(new SessionWriteLock(live.SessionId), cancellationToken);
        await using var work = unitOfWork.Begin();
        var session = await work.Store.AgentSessions.GetRequiredAsync(live.SessionId, cancellationToken);
        foreach (var entry in denied)
        {
            live.TakeInput(entry.Request.RequestId);
            pendingInputs.Resolve(work, entry.Id, PendingInputStatusContract.Answered, answer);
        }

        await applier.ApplyAsync(work, session, [new PromptSent(text, [])], null, publishEach: true, cancellationToken);
        await work.CommitAsync(cancellationToken);
        return true;
    }
}

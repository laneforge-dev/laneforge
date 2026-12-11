using Laneforge.Core.Attachments;
using Laneforge.Core.Attachments.Models;
using Laneforge.Host.Features.Agents.Exceptions;
using Laneforge.Host.Features.Agents.Extensions;

namespace Laneforge.Host.Features.Agents.Services;

internal sealed partial class AgentSessionManager
{
    public async Task<AgentSessionContract> StartAsync(
        StoredRepository repository,
        AgentVendor vendor,
        string laneName,
        string baseBranch,
        string prompt,
        IReadOnlyList<StagedAttachment> stagedAttachments,
        string mode,
        bool conciseResponses,
        bool compactCommandOutput,
        CancellationToken cancellationToken)
    {
        _ = FindAdapter(vendor);
        var lane = await laneManager.CreateAsync(repository, laneName, baseBranch, cancellationToken);
        radarRefreshRequests.Request(repository.Id);
        return await StartInLaneCoreAsync(
            repository,
            vendor,
            lane,
            ownsLane: true,
            prompt,
            stagedAttachments,
            mode,
            conciseResponses,
            compactCommandOutput,
            cancellationToken);
    }

    public Task<AgentSessionContract> StartInLaneAsync(
        StoredRepository repository,
        AgentVendor vendor,
        StoredLane lane,
        string prompt,
        IReadOnlyList<StagedAttachment> stagedAttachments,
        string mode,
        bool conciseResponses,
        bool compactCommandOutput,
        CancellationToken cancellationToken) =>
        StartInLaneCoreAsync(
            repository,
            vendor,
            lane,
            ownsLane: false,
            prompt,
            stagedAttachments,
            mode,
            conciseResponses,
            compactCommandOutput,
            cancellationToken);

    private async Task<AgentSessionContract> StartInLaneCoreAsync(
        StoredRepository repository,
        AgentVendor vendor,
        StoredLane lane,
        bool ownsLane,
        string prompt,
        IReadOnlyList<StagedAttachment> stagedAttachments,
        string mode,
        bool conciseResponses,
        bool compactCommandOutput,
        CancellationToken cancellationToken)
    {
        var adapter = FindAdapter(vendor);
        var now = timeProvider.GetUtcNow();
        var session = new AgentSession(
            Guid.NewGuid(),
            AgentSessionKind.Managed,
            vendor,
            repository.Id,
            lane.Id,
            null,
            lane.WorktreePath,
            mode,
            AgentSessionStatus.Starting,
            AgentSessionTitle.FromPrompt(prompt, stagedAttachments),
            null,
            now,
            now,
            conciseResponses: conciseResponses,
            compactCommandOutput: compactCommandOutput);
        try
        {
            session = await writer.AddAsync(session, cancellationToken);
        }
        catch when (ownsLane)
        {
            using (radarWatcher.Suspend(repository.Id, lane.WorktreePath))
            {
                await laneManager.RemoveAsync(repository, lane, CancellationToken.None);
            }

            throw;
        }

        var committed = await attachments.CommitAsync(session.Id, stagedAttachments, cancellationToken);
        await LaunchAndSendAsync(session, adapter, null, attachmentPlanner.Plan(vendor, prompt, committed), cancellationToken);
        return await GetContractAsync(session.Id, cancellationToken);
    }

    public Task<AgentSessionContract> SendAsync(
        Guid sessionId,
        string text,
        IReadOnlyList<StagedAttachment> stagedAttachments,
        CancellationToken cancellationToken) =>
        WithLifecycleLockAsync(sessionId, () => SendCoreAsync(sessionId, text, stagedAttachments, cancellationToken), cancellationToken);

    private async Task<AgentSessionContract> SendCoreAsync(
        Guid sessionId,
        string text,
        IReadOnlyList<StagedAttachment> stagedAttachments,
        CancellationToken cancellationToken)
    {
        var session = await GetManagedAsync(sessionId, cancellationToken);
        var committed = await attachments.CommitAsync(sessionId, stagedAttachments, cancellationToken);
        if (TryGetActiveLive(sessionId) is not null)
        {
            var byPath = AgentAttachmentPlanner.ByPath(text, committed);
            if (await DenyOpenRequestsAsync(sessionId, byPath.AgentText))
            {
                await ApplyEventAsync(sessionId, PromptEvent(byPath));
                return await GetContractAsync(sessionId, cancellationToken);
            }
        }

        var prompt = attachmentPlanner.Plan(session.Vendor, text, committed);

        if (TryGetActiveLive(sessionId) is { } live
            && (live.Mode == ModeOf(session) || session.Status == AgentSessionStatus.Running))
        {
            await SendToRunAsync(sessionId, live.Run, prompt, session.Status, false, cancellationToken);
            return await GetContractAsync(sessionId, cancellationToken);
        }

        await ReplaceRunAsync(sessionId);
        session = await GetManagedAsync(sessionId, cancellationToken);
        if (session.ExternalSessionId is null && session.Status is not AgentSessionStatus.Idle)
        {
            throw new AgentNotResumableException(sessionId);
        }

        if (session is { Vendor: AgentVendor.ClaudeCode, ExternalSessionId: { } externalId }
            && await terminalProcesses.IsActiveAsync(externalId, cancellationToken) is true)
        {
            throw new AgentSessionActiveException(sessionId);
        }

        await LaunchAndSendAsync(session, FindAdapter(session.Vendor), session.ExternalSessionId, prompt, cancellationToken);
        return await GetContractAsync(sessionId, cancellationToken);
    }

    public Task<AgentSessionContract> ClearAsync(Guid sessionId, CancellationToken cancellationToken) =>
        WithLifecycleLockAsync(sessionId, () => ClearCoreAsync(sessionId, cancellationToken), cancellationToken);

    private async Task<AgentSessionContract> ClearCoreAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        await GetManagedAsync(sessionId, cancellationToken);
        await ReplaceRunAsync(sessionId);
        await ApplyEventAsync(sessionId, new AgentEvent(AgentEventKind.Cleared, Status: AgentSessionStatus.Idle));
        return await GetContractAsync(sessionId, cancellationToken);
    }

    public Task<AgentSessionContract> ChangeModeAsync(Guid sessionId, string mode, CancellationToken cancellationToken) =>
        WithLifecycleLockAsync(sessionId, () => ChangeModeCoreAsync(sessionId, mode, cancellationToken), cancellationToken);

    private async Task<AgentSessionContract> ChangeModeCoreAsync(Guid sessionId, string mode, CancellationToken cancellationToken)
    {
        var session = await GetManagedAsync(sessionId, cancellationToken);
        if (ModeOf(session) == mode)
        {
            return await GetContractAsync(sessionId, cancellationToken);
        }

        await ApplyEventAsync(sessionId, new AgentEvent(AgentEventKind.ModeChanged, Text: mode));
        if (session.Status != AgentSessionStatus.Running)
        {
            await ReplaceRunAsync(sessionId);
        }

        return await GetContractAsync(sessionId, cancellationToken);
    }

    public async Task<AgentSessionContract> InterruptAsync(Guid sessionId, CancellationToken cancellationToken)
        => await lifecycleLocks.RunAsync(sessionId, async () =>
        {
            await GetManagedAsync(sessionId, cancellationToken);
            if (TryGetActiveRun(sessionId) is { } run)
            {
                await run.InterruptAsync(cancellationToken);
                await pendingInputs.ResolveAllAsync(sessionId, PendingInputStatus.Cancelled);
            }

            return await GetContractAsync(sessionId, cancellationToken);
        }, cancellationToken);

    public Task<AgentSessionContract> StopAsync(Guid sessionId, CancellationToken cancellationToken) =>
        WithLifecycleLockAsync(sessionId, () => StopCoreAsync(sessionId, cancellationToken), cancellationToken);

    private async Task<AgentSessionContract> StopCoreAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        var session = await GetManagedAsync(sessionId, cancellationToken);
        if (registry.Runs.TryGetValue(sessionId, out var live))
        {
            await live.Run.StopAsync(cancellationToken);
            await live.Pump;
        }
        else if (ActiveStatuses.Contains(session.Status) || session.Status == AgentSessionStatus.Resumable)
        {
            await ApplyEventAsync(sessionId, new AgentEvent(AgentEventKind.Status, Status: AgentSessionStatus.Stopped));
        }

        return await GetContractAsync(sessionId, cancellationToken);
    }

    public Task<bool> ReturnToTerminalAsync(Guid sessionId, string externalSessionId, CancellationToken cancellationToken) =>
        WithLifecycleLockAsync(sessionId, async () =>
        {
            var session = await GetManagedAsync(sessionId, cancellationToken);
            if (!string.Equals(session.ExternalSessionId, externalSessionId, StringComparison.OrdinalIgnoreCase))
            {
                throw new AgentNotResumableException(sessionId);
            }

            if (session.Status is AgentSessionStatus.Starting or AgentSessionStatus.Running && IsLive(sessionId))
            {
                return false;
            }

            await ReplaceRunAsync(sessionId);
            await ingestor.ReturnToTerminalAsync(sessionId, CancellationToken.None);
            return true;
        }, cancellationToken);

    private async Task<T> WithLifecycleLockAsync<T>(Guid sessionId, Func<Task<T>> action, CancellationToken cancellationToken)
        => await lifecycleLocks.RunAsync(sessionId, action, cancellationToken);

    private async Task<AgentSession> GetManagedAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        var session = await database.AgentSessions.GetRequiredAsync(sessionId, cancellationToken);
        return session.Kind == AgentSessionKind.Managed ? session : throw new AgentNotManagedException(sessionId);
    }
}

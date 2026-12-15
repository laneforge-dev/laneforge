using Laneforge.Agents.Models.Sessions;
using Laneforge.App.Abstraction.Costs;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Attachments;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Events;
using Laneforge.App.Sessions.Exceptions;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.App.Settings;
using Laneforge.App.Settings.Models;
using Laneforge.App.Workspaces.Lanes.Exceptions;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Sessions.Start;

internal sealed class StartSessionHandler(
    IUnitOfWorkFactory unitOfWork,
    StartAgentChooser chooser,
    IBudgetGuard budget,
    ISettings<GeneralSettings> general,
    SessionStarter starter,
    PromptSender prompts,
    AttachmentStore attachments,
    SessionViews views,
    ILaneforgeStore store,
    TimeProvider time) : ICommandHandler<StartSessionCommand, AgentSessionContract>
{
    public async ValueTask<AgentSessionContract> Handle(StartSessionCommand command, CancellationToken cancellationToken)
    {
        budget.EnsureNewWorkAllowed(null);
        var agent = await chooser.ChooseAsync(command.AgentId, cancellationToken);
        var settings = general.Current;
        var staged = await attachments.ResolveStagedAsync(command.AttachmentIds, cancellationToken);

        await using var work = unitOfWork.Begin();
        var lane = await work.Store.Lanes.Active().FirstOrDefaultAsync(row => row.Id == command.LaneId, cancellationToken)
                   ?? throw new LaneNotFoundException(command.LaneId);
        if (lane.Kind == LaneKind.Main || lane.WorktreePath is not { Length: > 0 } cwd)
        {
            throw new LaneReadOnlyException(lane.Id);
        }

        var session = AgentSessionFactory.NewManaged(
            agent.Descriptor.Id,
            lane,
            cwd,
            command.Mode ?? settings.DefaultMode,
            command.ConciseResponses ?? settings.ConciseResponses,
            command.CompactCommandOutput ?? settings.CompactCommandOutput,
            AgentSessionTitle.FromPrompt(command.Prompt, staged),
            time.GetUtcNow());
        work.Store.AgentSessions.Add(session);
        var stored = await attachments.CommitAsync(work, session.Id, staged, cancellationToken);
        work.Events.Publish(new AgentSessionChanged(session.Id, await views.ToContractAsync(session, cancellationToken)));
        try
        {
            await work.CommitAsync(cancellationToken);
        }
        catch
        {
            attachments.RemoveFolders(session.Id, staged);
            throw;
        }

        var live = await starter.LaunchAsync(session, null, cancellationToken);
        await prompts.SendAsync(live, new AgentPrompt(command.Prompt, stored), AgentSessionStatusContract.Failed, replaceOnFailure: true, cancellationToken);
        return await views.ToContractAsync(await store.AgentSessions.GetRequiredAsync(session.Id, cancellationToken), cancellationToken);
    }
}

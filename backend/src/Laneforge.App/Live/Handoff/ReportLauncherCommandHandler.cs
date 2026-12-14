using Laneforge.Agents.Models.Launcher;
using Mediator;

namespace Laneforge.App.Live.Handoff;

internal sealed class ReportLauncherCommandHandler : ICommandHandler<ReportLauncherCommand, AgentLaunchDecision>
{
    public ValueTask<AgentLaunchDecision> Handle(ReportLauncherCommand command, CancellationToken cancellationToken) =>
        ValueTask.FromResult(AgentLaunchDecision.Run);
}

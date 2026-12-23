using Laneforge.Agents.Models.Launcher;
using Mediator;

namespace Laneforge.App.Live.Handoff;

internal sealed record ReportLauncherCommand(AgentLaunchReport Report) : ICommand<AgentLaunchDecision>;

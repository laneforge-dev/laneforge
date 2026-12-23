using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Agent.CheckItem;

public sealed record CheckAgentTaskItemCommand(AgentCaller Caller, int Index, bool Checked) : ICommand<TaskContract>;

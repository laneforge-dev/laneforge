using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Agent.Update;

public sealed record UpdateAgentTaskCommand(AgentCaller Caller, long Revision, string? Title, string? Description) : ICommand<TaskContract>;

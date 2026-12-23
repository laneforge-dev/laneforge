using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Agent.Create;

public sealed record CreateAgentTaskCommand(
    AgentCaller Caller,
    string? Title,
    string? Description,
    TaskPriorityContract? Priority,
    IReadOnlyList<string>? Labels) : ICommand<TaskContract>;

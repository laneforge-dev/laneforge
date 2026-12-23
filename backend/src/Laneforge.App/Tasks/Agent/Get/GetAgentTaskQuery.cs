using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Agent.Get;

public sealed record GetAgentTaskQuery(AgentCaller Caller) : IQuery<TaskContract>;

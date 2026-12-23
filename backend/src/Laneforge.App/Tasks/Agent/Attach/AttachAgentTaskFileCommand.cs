using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Agent.Attach;

public sealed record AttachAgentTaskFileCommand(AgentCaller Caller, string? Path, bool Inline) : ICommand<TaskContract>;

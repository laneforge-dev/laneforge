using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Issues.Link;

public sealed record LinkTaskIssueCommand(Guid TaskId, int Number) : ICommand<TaskContract>;

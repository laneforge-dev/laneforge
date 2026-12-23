using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Issues.Refresh;

public sealed record RefreshTaskFromIssueCommand(Guid TaskId, long Revision) : ICommand<TaskContract>;

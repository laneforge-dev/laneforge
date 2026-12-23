using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Workspaces.Lanes;

namespace Laneforge.App.Tasks.StartLane;

internal sealed class StartTaskLaneValidator(IAgentFactory agents) : IValidator<StartTaskLaneCommand>
{
    public void Validate(StartTaskLaneCommand command, ref ValidationErrors errors)
    {
        ValidateTasks(command.TaskIds, ref errors);
        if (command.StartAgent && errors.Require(ValidationRules.NotEmpty(command.Agent), nameof(command.Agent), ValidationTexts.Required("Agent cannot be empty.")))
        {
            errors.Require(IsKnown(command.Agent!), nameof(command.Agent), ValidationTexts.Unknown("Agent", command.Agent));
        }

        ValidateLane(command, ref errors);

        errors.Require(
            command.PermissionMode is null || AgentModes.All.Contains(command.PermissionMode),
            nameof(command.PermissionMode),
            ValidationTexts.NotAllowed("PermissionMode", AgentModes.All));
        errors.Require(
            ValidationRules.MaximumLength(command.Instructions, TaskLimits.MaximumDescriptionLength),
            nameof(command.Instructions),
            ValidationTexts.LengthOutOfRange("Instructions", 0, TaskLimits.MaximumDescriptionLength));
        SessionModelRules.Validate(command.Model, command.Effort, ref errors);
    }

    private static void ValidateTasks(IReadOnlyList<Guid>? taskIds, ref ValidationErrors errors)
    {
        if (!errors.Require(taskIds is { Count: > 0 }, nameof(StartTaskLaneCommand.TaskIds), ValidationTexts.Required("Task ids cannot be empty.")))
        {
            return;
        }

        errors.Require(
            taskIds!.Count <= TaskLimits.MaximumLaneTasks,
            nameof(StartTaskLaneCommand.TaskIds),
            ValidationTexts.OutOfRange("TaskIds", 1, TaskLimits.MaximumLaneTasks));
        foreach (var taskId in taskIds)
        {
            if (!errors.Require(ValidationRules.NotEmpty(taskId), nameof(StartTaskLaneCommand.TaskIds), ValidationTexts.Required("Task id cannot be empty.")))
            {
                return;
            }
        }
    }

    private static void ValidateLane(StartTaskLaneCommand command, ref ValidationErrors errors)
    {
        if (command.LaneId is { } laneId)
        {
            errors.Require(ValidationRules.NotEmpty(laneId), nameof(command.LaneId), ValidationTexts.Required("Lane id cannot be empty."));
            errors.Require(command.BranchName is null, nameof(command.BranchName), ValidationTexts.Exclusive("laneId", "branchName"));
            errors.Require(command.LaneName is null, nameof(command.LaneName), ValidationTexts.Exclusive("laneId", "laneName"));
            errors.Require(command.BaseBranch is null, nameof(command.BaseBranch), ValidationTexts.Exclusive("laneId", "baseBranch"));
            return;
        }

        errors.Require(command.BaseBranch is null || ValidationRules.NotEmpty(command.BaseBranch), nameof(command.BaseBranch), ValidationTexts.BaseBranchRequired);
        errors.Require(command.LaneName is null || LaneNameRules.IsValid(command.LaneName), nameof(command.LaneName), ValidationTexts.LaneNameInvalid);
        errors.Require(
            string.IsNullOrWhiteSpace(command.BranchName) || BranchNameRules.IsValid(command.BranchName.Trim()),
            nameof(command.BranchName),
            ValidationTexts.BranchNameInvalid);
    }

    private bool IsKnown(string agentId)
    {
        foreach (var agent in agents.All)
        {
            if (string.Equals(agent.Descriptor.Id.Value, agentId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}

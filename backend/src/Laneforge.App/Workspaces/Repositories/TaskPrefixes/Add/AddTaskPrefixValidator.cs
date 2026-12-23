using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Workspaces.Repositories.TaskPrefixes.Add;

internal sealed class AddTaskPrefixValidator : IValidator<AddTaskPrefixCommand>
{
    public void Validate(AddTaskPrefixCommand command, ref ValidationErrors errors) =>
        errors.Require(TaskPrefixRules.IsValid(command.Normalized), nameof(command.Prefix), ValidationTexts.TaskPrefixInvalid);
}

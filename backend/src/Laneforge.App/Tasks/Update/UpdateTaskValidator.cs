using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;
using Laneforge.Contracts.Tasks.Models;

namespace Laneforge.App.Tasks.Update;

internal sealed class UpdateTaskValidator : IValidator<UpdateTaskCommand>
{
    public void Validate(UpdateTaskCommand command, ref ValidationErrors errors)
    {
        if (command.Title is not null)
        {
            TaskLimits.Title(command.Title, ref errors);
        }

        TaskLimits.Description(command.Description, ref errors);
        TaskLimits.Labels(command.Labels, ref errors);
        errors.Require(command.Priority is null || ValidationRules.IsDefined(command.Priority.Value), nameof(command.Priority), ValidationTexts.NotAllowed<TaskPriorityContract>("Priority"));
    }
}

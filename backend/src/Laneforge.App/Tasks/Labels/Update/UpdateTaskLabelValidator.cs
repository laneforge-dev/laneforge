using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Tasks.Labels.Update;

internal sealed class UpdateTaskLabelValidator : IValidator<UpdateTaskLabelCommand>
{
    public void Validate(UpdateTaskLabelCommand command, ref ValidationErrors errors)
    {
        if (command.Name is not null)
        {
            TaskLabelRules.Name(command.Name, ref errors);
        }

        if (command.Color is not null)
        {
            TaskLabelRules.Color(command.Color, ref errors);
        }
    }
}

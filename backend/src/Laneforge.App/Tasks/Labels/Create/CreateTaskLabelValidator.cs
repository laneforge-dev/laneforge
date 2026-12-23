using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Tasks.Labels.Create;

internal sealed class CreateTaskLabelValidator : IValidator<CreateTaskLabelCommand>
{
    public void Validate(CreateTaskLabelCommand command, ref ValidationErrors errors)
    {
        TaskLabelRules.Name(command.Name, ref errors);
        TaskLabelRules.Color(command.Color, ref errors);
    }
}

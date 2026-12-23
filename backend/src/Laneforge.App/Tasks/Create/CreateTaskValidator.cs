using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;
using Laneforge.Contracts.Tasks.Models;

namespace Laneforge.App.Tasks.Create;

internal sealed class CreateTaskValidator : IValidator<CreateTaskCommand>
{
    public void Validate(CreateTaskCommand command, ref ValidationErrors errors)
    {
        errors.Require(ValidationRules.NotEmpty(command.RepositoryId), nameof(command.RepositoryId), ValidationTexts.Required("Repository id cannot be empty."));
        TaskLimits.Title(command.Title, ref errors);
        TaskLimits.Description(command.Description, ref errors);
        TaskLimits.Labels(command.Labels, ref errors);
        errors.Require(command.Status is null || ValidationRules.IsDefined(command.Status.Value), nameof(command.Status), ValidationTexts.NotAllowed<TaskStatusContract>("Status"));
        errors.Require(command.Priority is null || ValidationRules.IsDefined(command.Priority.Value), nameof(command.Priority), ValidationTexts.NotAllowed<TaskPriorityContract>("Priority"));
    }
}

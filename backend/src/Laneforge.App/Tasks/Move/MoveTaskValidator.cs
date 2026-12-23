using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;
using Laneforge.Contracts.Tasks.Models;

namespace Laneforge.App.Tasks.Move;

internal sealed class MoveTaskValidator : IValidator<MoveTaskCommand>
{
    public void Validate(MoveTaskCommand command, ref ValidationErrors errors)
    {
        errors.Require(ValidationRules.IsDefined(command.Status), nameof(command.Status), ValidationTexts.NotAllowed<TaskStatusContract>("Status"));
        errors.Require(command.AfterTaskId != command.TaskId || command.AfterTaskId is null, nameof(command.AfterTaskId), ValidationTexts.Unknown("AfterTaskId", null));
        errors.Require(command.BeforeTaskId != command.TaskId || command.BeforeTaskId is null, nameof(command.BeforeTaskId), ValidationTexts.Unknown("BeforeTaskId", null));
    }
}

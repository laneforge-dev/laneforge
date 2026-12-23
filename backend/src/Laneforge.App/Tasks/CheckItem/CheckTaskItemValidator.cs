using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Tasks.CheckItem;

internal sealed class CheckTaskItemValidator : IValidator<CheckTaskItemCommand>
{
    public void Validate(CheckTaskItemCommand command, ref ValidationErrors errors) =>
        errors.Require(command.Index >= 0, nameof(command.Index), ValidationTexts.Negative("Index"));
}

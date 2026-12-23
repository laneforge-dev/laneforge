using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Workspaces.Repositories.TaskPrefixes.MakeDefault;

internal sealed class MakeDefaultTaskPrefixValidator : IValidator<MakeDefaultTaskPrefixCommand>
{
    public void Validate(MakeDefaultTaskPrefixCommand command, ref ValidationErrors errors) =>
        errors.Require(TaskPrefixRules.IsValid(command.Normalized), nameof(command.Prefix), ValidationTexts.TaskPrefixInvalid);
}

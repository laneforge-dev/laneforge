using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Workspaces.Lanes.Rename;

internal sealed class RenameLaneValidator : IValidator<RenameLaneCommand>
{
    public void Validate(RenameLaneCommand command, ref ValidationErrors errors)
    {
        errors.Require(ValidationRules.NotEmpty(command.RepositoryId), nameof(command.RepositoryId), ValidationTexts.Required("Repository id cannot be empty."));
        errors.Require(ValidationRules.NotEmpty(command.LaneId), nameof(command.LaneId), ValidationTexts.Required("Lane id cannot be empty."));
        errors.Require(LaneNameRules.IsValid(command.Name), nameof(command.Name), ValidationTexts.LaneNameInvalid);
    }
}

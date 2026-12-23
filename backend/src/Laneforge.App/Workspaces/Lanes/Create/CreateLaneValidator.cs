using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Workspaces.Lanes.Create;

internal sealed class CreateLaneValidator : IValidator<CreateLaneCommand>
{
    public void Validate(CreateLaneCommand command, ref ValidationErrors errors)
    {
        errors.Require(ValidationRules.NotEmpty(command.RepositoryId), nameof(command.RepositoryId), ValidationTexts.Required("Repository id cannot be empty."));
        errors.Require(
            LaneNameRules.IsValid(command.Name),
            nameof(command.Name),
            ValidationTexts.LaneNameInvalid);
        errors.Require(command.BaseBranch is null || ValidationRules.NotEmpty(command.BaseBranch), nameof(command.BaseBranch), ValidationTexts.BaseBranchRequired);
        errors.Require(
            string.IsNullOrWhiteSpace(command.Branch) || BranchNameRules.IsValid(command.Branch.Trim()),
            nameof(command.Branch),
            ValidationTexts.BranchNameInvalid);
    }
}

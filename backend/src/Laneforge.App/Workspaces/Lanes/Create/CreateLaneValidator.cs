using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Workspaces.Lanes.Create;

internal sealed class CreateLaneValidator : IValidator<CreateLaneCommand>
{
    public void Validate(CreateLaneCommand command, ref ValidationErrors errors)
    {
        errors.Require(ValidationRules.NotEmpty(command.RepositoryId), nameof(command.RepositoryId), "Repository id cannot be empty.");
        errors.Require(
            command.Name is not null && LaneNameRules.IsValid(command.Name),
            nameof(command.Name),
            "Lane names use 1-64 lowercase letters, digits or dashes, start with a letter or digit, and cannot be 'main'.");
        errors.Require(command.BaseBranch is null || ValidationRules.NotEmpty(command.BaseBranch), nameof(command.BaseBranch), "Base branch cannot be blank.");
    }
}

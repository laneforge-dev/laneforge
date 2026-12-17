using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Workspaces.Repositories.Register;

internal sealed class RegisterRepositoryValidator : IValidator<RegisterRepositoryCommand>
{
    public void Validate(RegisterRepositoryCommand command, ref ValidationErrors errors)
    {
        if (errors.Require(ValidationRules.NotEmpty(command.Path), nameof(command.Path), ValidationTexts.PathRequired))
        {
            errors.Require(Path.IsPathFullyQualified(command.Path), nameof(command.Path), ValidationTexts.PathNotAbsolute);
        }

        errors.Require(command.BaseBranch is null || ValidationRules.NotEmpty(command.BaseBranch), nameof(command.BaseBranch), ValidationTexts.BaseBranchRequired);
    }
}

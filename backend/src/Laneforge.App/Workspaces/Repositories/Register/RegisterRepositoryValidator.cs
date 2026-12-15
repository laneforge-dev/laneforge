using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Workspaces.Repositories.Register;

internal sealed class RegisterRepositoryValidator : IValidator<RegisterRepositoryCommand>
{
    public void Validate(RegisterRepositoryCommand command, ref ValidationErrors errors)
    {
        if (errors.Require(ValidationRules.NotEmpty(command.Path), nameof(command.Path), "Path cannot be empty."))
        {
            errors.Require(Path.IsPathFullyQualified(command.Path), nameof(command.Path), "Path must be an absolute path.");
        }

        errors.Require(command.BaseBranch is null || ValidationRules.NotEmpty(command.BaseBranch), nameof(command.BaseBranch), "Base branch cannot be blank.");
    }
}

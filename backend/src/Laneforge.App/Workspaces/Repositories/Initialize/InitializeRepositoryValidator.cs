using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Workspaces.Repositories.Initialize;

internal sealed class InitializeRepositoryValidator : IValidator<InitializeRepositoryCommand>
{
    public void Validate(InitializeRepositoryCommand command, ref ValidationErrors errors)
    {
        if (errors.Require(ValidationRules.NotEmpty(command.Path), nameof(command.Path), ValidationTexts.PathRequired))
        {
            errors.Require(Path.IsPathFullyQualified(command.Path), nameof(command.Path), ValidationTexts.PathNotAbsolute);
        }
    }
}

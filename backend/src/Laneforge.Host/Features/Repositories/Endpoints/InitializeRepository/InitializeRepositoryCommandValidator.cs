namespace Laneforge.Host.Features.Repositories.Endpoints.InitializeRepository;

[SingletonService(typeof(IValidator<InitializeRepositoryCommand>))]
internal sealed class InitializeRepositoryCommandValidator : Validator<InitializeRepositoryCommand>
{
    public override void Validate(InitializeRepositoryCommand command, ValidationErrors errors)
    {
        if (errors.Require(ValidationRules.NotEmpty(command.Path), nameof(command.Path), "Path cannot be empty."))
        {
            errors.Require(Path.IsPathFullyQualified(command.Path), nameof(command.Path), "Path must be an absolute path.");
        }
    }
}

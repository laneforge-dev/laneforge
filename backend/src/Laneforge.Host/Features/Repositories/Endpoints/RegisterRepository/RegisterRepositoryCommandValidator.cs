namespace Laneforge.Host.Features.Repositories.Endpoints.RegisterRepository;

[SingletonService(typeof(IValidator<RegisterRepositoryCommand>))]
internal sealed class RegisterRepositoryCommandValidator : Validator<RegisterRepositoryCommand>
{
    public override void Validate(RegisterRepositoryCommand command, ValidationErrors errors)
    {
        if (errors.Require(ValidationRules.NotEmpty(command.Path), nameof(command.Path), "Path cannot be empty."))
        {
            errors.Require(Path.IsPathFullyQualified(command.Path), nameof(command.Path), "Path must be an absolute path.");
        }

        errors.Require(
            command.BaseBranch is null || (command.BaseBranch.Length > 0 && !command.BaseBranch.Any(char.IsWhiteSpace)),
            nameof(command.BaseBranch),
            "Base branch cannot be empty or contain whitespace.");
    }
}

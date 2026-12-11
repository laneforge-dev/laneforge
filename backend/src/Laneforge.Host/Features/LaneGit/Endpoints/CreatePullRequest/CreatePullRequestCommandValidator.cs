namespace Laneforge.Host.Features.LaneGit.Endpoints.CreatePullRequest;

[SingletonService(typeof(IValidator<CreatePullRequestCommand>))]
internal sealed class CreatePullRequestCommandValidator : Validator<CreatePullRequestCommand>
{
    public const int MaximumTitleLength = 256;
    public const int MaximumBodyLength = 65536;

    public override void Validate(CreatePullRequestCommand command, ValidationErrors errors)
    {
        if (errors.Require(ValidationRules.NotEmpty(command.Title), nameof(command.Title), "Title cannot be empty."))
        {
            errors.Require(
                ValidationRules.MaximumLength(command.Title, MaximumTitleLength),
                nameof(command.Title),
                $"Title can be at most {MaximumTitleLength} characters.");
        }

        errors.Require(
            ValidationRules.MaximumLength(command.Body, MaximumBodyLength),
            nameof(command.Body),
            $"Body can be at most {MaximumBodyLength} characters.");
    }
}

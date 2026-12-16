using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Workspaces.LaneGit.PullRequests.Create;

internal sealed class CreatePullRequestValidator : IValidator<CreatePullRequestCommand>
{
    public void Validate(CreatePullRequestCommand command, ref ValidationErrors errors)
    {
        errors.Require(ValidationRules.NotEmpty(command.Title), nameof(command.Title), ValidationTexts.Required("Title cannot be empty."));
        errors.Require(command.Body is not null, nameof(command.Body), ValidationTexts.Required("Body is required."));
    }
}

using Laneforge.Core.Lanes;

namespace Laneforge.Host.Features.Radar.Endpoints.CreateLane;

[SingletonService(typeof(IValidator<CreateLaneCommand>))]
internal sealed class CreateLaneCommandValidator : Validator<CreateLaneCommand>
{
    public override void Validate(CreateLaneCommand command, ValidationErrors errors)
    {
        errors.Require(
            ValidationRules.NotEmpty(command.RepositoryId),
            nameof(command.RepositoryId),
            "Repository id cannot be empty.");

        errors.Require(
            LaneNameRules.IsValid(command.Name),
            nameof(command.Name),
            "Lane name must be 1-64 lowercase letters, digits and dashes, starting with a letter or digit.");

        errors.Require(
            command.BaseBranch is null || ValidationRules.NotEmpty(command.BaseBranch),
            nameof(command.BaseBranch),
            "Base branch cannot be blank.");
    }
}

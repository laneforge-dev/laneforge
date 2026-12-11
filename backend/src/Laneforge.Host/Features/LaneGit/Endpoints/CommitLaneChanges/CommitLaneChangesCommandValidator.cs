namespace Laneforge.Host.Features.LaneGit.Endpoints.CommitLaneChanges;

[SingletonService(typeof(IValidator<CommitLaneChangesCommand>))]
internal sealed class CommitLaneChangesCommandValidator : Validator<CommitLaneChangesCommand>
{
    public const int MaximumMessageLength = 65536;

    public override void Validate(CommitLaneChangesCommand command, ValidationErrors errors)
    {
        if (errors.Require(ValidationRules.NotEmpty(command.Message), nameof(command.Message), "Commit message cannot be empty."))
        {
            errors.Require(
                ValidationRules.MaximumLength(command.Message, MaximumMessageLength),
                nameof(command.Message),
                $"Commit message can be at most {MaximumMessageLength} characters.");
        }

        errors.Require(command.Paths.Count > 0, nameof(command.Paths), "Select at least one file to commit.");
    }
}

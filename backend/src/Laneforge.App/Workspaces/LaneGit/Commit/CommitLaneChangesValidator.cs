using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;
using Laneforge.App.Workspaces.Lanes.Files;

namespace Laneforge.App.Workspaces.LaneGit.Commit;

internal sealed class CommitLaneChangesValidator : IValidator<CommitLaneChangesCommand>
{
    private const int MaximumMessageLength = 65536;

    public void Validate(CommitLaneChangesCommand command, ref ValidationErrors errors)
    {
        errors.Require(
            ValidationRules.NotEmpty(command.Message) && ValidationRules.MaximumLength(command.Message, MaximumMessageLength),
            nameof(command.Message),
            ValidationTexts.LengthOutOfRange("Message", 1, MaximumMessageLength));
        if (errors.Require(command.Paths is { Count: > 0 }, nameof(command.Paths), ValidationTexts.NoFileSelected))
        {
            foreach (var path in command.Paths)
            {
                LaneValidationRules.RepositoryPath(ref errors, path, nameof(command.Paths));
            }
        }
    }
}

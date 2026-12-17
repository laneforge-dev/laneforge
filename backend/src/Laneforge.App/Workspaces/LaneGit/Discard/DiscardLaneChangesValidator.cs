using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;
using Laneforge.App.Workspaces.Lanes.Files;

namespace Laneforge.App.Workspaces.LaneGit.Discard;

internal sealed class DiscardLaneChangesValidator : IValidator<DiscardLaneChangesCommand>
{
    public void Validate(DiscardLaneChangesCommand command, ref ValidationErrors errors)
    {
        if (errors.Require(command.Paths is { Count: > 0 }, nameof(command.Paths), ValidationTexts.NoFileSelected))
        {
            foreach (var path in command.Paths)
            {
                LaneValidationRules.RepositoryPath(ref errors, path, nameof(command.Paths));
            }
        }
    }
}

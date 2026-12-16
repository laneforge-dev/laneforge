using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;
using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.App.Workspaces.Lanes.Deletions.Request;

internal sealed class RequestLaneDeletionValidator : IValidator<RequestLaneDeletionCommand>
{
    public void Validate(RequestLaneDeletionCommand command, ref ValidationErrors errors) =>
        errors.Require(ValidationRules.IsDefined(command.Mode), nameof(command.Mode), ValidationTexts.NotAllowed<LaneDeletionMode>("Mode"));
}

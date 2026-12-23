using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;
using Laneforge.App.Sessions.Models;

namespace Laneforge.App.Sessions.ChangeModel;

internal sealed class ChangeSessionModelValidator : IValidator<ChangeSessionModelCommand>
{
    public void Validate(ChangeSessionModelCommand command, ref ValidationErrors errors) =>
        SessionModelRules.Validate(command.Model, command.Effort, ref errors);
}

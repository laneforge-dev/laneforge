using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Sessions;
using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Sessions.ChangeMode;

internal sealed class ChangeSessionModeValidator : IValidator<ChangeSessionModeCommand>
{
    public void Validate(ChangeSessionModeCommand command, ref ValidationErrors errors) =>
        errors.Require(
            AgentModes.All.Contains(command.Mode),
            nameof(command.Mode),
            $"Mode must be one of: {string.Join(", ", AgentModes.All)}.");
}

using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Sessions;
using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Sessions.PendingInputs.Answer;

internal sealed class AnswerPendingInputValidator : IValidator<AnswerPendingInputCommand>
{
    public void Validate(AnswerPendingInputCommand command, ref ValidationErrors errors)
    {
        errors.Require(ValidationRules.IsDefined(command.Decision), nameof(command.Decision), "Decision must be Allow, AllowForSession or Deny.");
        errors.Require(
            command.PlanMode is null || AgentModes.All.Contains(command.PlanMode),
            nameof(command.PlanMode),
            $"Plan mode must be one of: {string.Join(", ", AgentModes.All)}.");
    }
}

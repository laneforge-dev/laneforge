using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Sessions;
using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.PendingInputs.Answer;

internal sealed class AnswerPendingInputValidator : IValidator<AnswerPendingInputCommand>
{
    public void Validate(AnswerPendingInputCommand command, ref ValidationErrors errors)
    {
        errors.Require(ValidationRules.IsDefined(command.Decision), nameof(command.Decision), ValidationTexts.NotAllowed<PendingInputDecisionContract>("Decision"));
        errors.Require(
            command.PlanMode is null || AgentModes.All.Contains(command.PlanMode),
            nameof(command.PlanMode),
            ValidationTexts.NotAllowed("Plan mode", AgentModes.All));
    }
}

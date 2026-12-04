namespace Laneforge.Host.Features.PendingInputs.Endpoints.AnswerPendingInput;

[SingletonService(typeof(IValidator<AnswerPendingInputCommand>))]
internal sealed class AnswerPendingInputCommandValidator : Validator<AnswerPendingInputCommand>
{
    public override void Validate(AnswerPendingInputCommand command, ValidationErrors errors)
    {
        errors.Require(
            ValidationRules.IsDefined(command.Decision),
            nameof(command.Decision),
            "Decision must be Allow, AllowForSession or Deny.");

        errors.Require(
            command.PlanMode is null || AgentModes.All.Contains(command.PlanMode),
            nameof(command.PlanMode),
            $"Plan mode must be one of: {string.Join(", ", AgentModes.All)}.");
    }
}

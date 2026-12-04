namespace Laneforge.Host.Features.Agents.Endpoints.SendAgentMessage;

[SingletonService(typeof(IValidator<SendAgentMessageCommand>))]
internal sealed class SendAgentMessageCommandValidator : Validator<SendAgentMessageCommand>
{
    public override void Validate(SendAgentMessageCommand command, ValidationErrors errors) =>
        errors.Require(ValidationRules.NotEmpty(command.Prompt), nameof(command.Prompt), "Prompt cannot be empty.");
}

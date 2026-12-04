namespace Laneforge.Host.Features.Agents.Endpoints.ContinueAgent;

[SingletonService(typeof(IValidator<ContinueAgentCommand>))]
internal sealed class ContinueAgentCommandValidator : Validator<ContinueAgentCommand>
{
    public override void Validate(ContinueAgentCommand command, ValidationErrors errors) =>
        errors.Require(ValidationRules.NotEmpty(command.AgentId), nameof(command.AgentId), "Agent id cannot be empty.");
}

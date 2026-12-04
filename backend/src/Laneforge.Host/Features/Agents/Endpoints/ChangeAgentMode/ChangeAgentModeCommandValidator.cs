namespace Laneforge.Host.Features.Agents.Endpoints.ChangeAgentMode;

[SingletonService(typeof(IValidator<ChangeAgentModeCommand>))]
internal sealed class ChangeAgentModeCommandValidator : Validator<ChangeAgentModeCommand>
{
    public override void Validate(ChangeAgentModeCommand command, ValidationErrors errors) =>
        errors.Require(
            AgentModes.All.Contains(command.Mode),
            nameof(command.Mode),
            $"Mode must be one of: {string.Join(", ", AgentModes.All)}.");
}

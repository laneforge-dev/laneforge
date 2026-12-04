namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeCodeSessionEnd;

[SingletonService(typeof(IValidator<ClaudeCodeSessionEndCommand>))]
internal sealed class ClaudeCodeSessionEndCommandValidator : Validator<ClaudeCodeSessionEndCommand>
{
    public override void Validate(ClaudeCodeSessionEndCommand command, ValidationErrors errors) =>
        errors.Require(ValidationRules.NotEmpty(command.SessionId), nameof(command.SessionId), "session_id cannot be empty.");
}

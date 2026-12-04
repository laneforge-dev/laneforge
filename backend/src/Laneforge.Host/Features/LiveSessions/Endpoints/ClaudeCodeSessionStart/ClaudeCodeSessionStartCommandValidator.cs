namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeCodeSessionStart;

[SingletonService(typeof(IValidator<ClaudeCodeSessionStartCommand>))]
internal sealed class ClaudeCodeSessionStartCommandValidator : Validator<ClaudeCodeSessionStartCommand>
{
    public override void Validate(ClaudeCodeSessionStartCommand command, ValidationErrors errors) =>
        errors.Require(ValidationRules.NotEmpty(command.SessionId), nameof(command.SessionId), "session_id cannot be empty.");
}

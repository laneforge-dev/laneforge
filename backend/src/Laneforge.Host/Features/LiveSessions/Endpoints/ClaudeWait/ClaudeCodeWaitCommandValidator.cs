namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeWait;

[SingletonService(typeof(IValidator<ClaudeCodeWaitCommand>))]
internal sealed class ClaudeCodeWaitCommandValidator : Validator<ClaudeCodeWaitCommand>
{
    public override void Validate(ClaudeCodeWaitCommand command, ValidationErrors errors) =>
        errors.Require(ValidationRules.NotEmpty(command.SessionId), nameof(command.SessionId), "session_id cannot be empty.");
}

namespace Laneforge.Host.Features.LiveSessions.Endpoints.ClaudeCodeStop;

[SingletonService(typeof(IValidator<ClaudeCodeStopCommand>))]
internal sealed class ClaudeCodeStopCommandValidator : Validator<ClaudeCodeStopCommand>
{
    public override void Validate(ClaudeCodeStopCommand command, ValidationErrors errors) =>
        errors.Require(ValidationRules.NotEmpty(command.SessionId), nameof(command.SessionId), "session_id cannot be empty.");
}

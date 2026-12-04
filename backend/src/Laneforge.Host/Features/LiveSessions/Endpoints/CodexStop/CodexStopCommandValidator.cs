namespace Laneforge.Host.Features.LiveSessions.Endpoints.CodexStop;

[SingletonService(typeof(IValidator<CodexStopCommand>))]
internal sealed class CodexStopCommandValidator : Validator<CodexStopCommand>
{
    public override void Validate(CodexStopCommand command, ValidationErrors errors) =>
        errors.Require(ValidationRules.NotEmpty(command.SessionId), nameof(command.SessionId), "session_id cannot be empty.");
}

namespace Laneforge.Host.Features.LiveSessions.Endpoints.CodexSessionStart;

[SingletonService(typeof(IValidator<CodexSessionStartCommand>))]
internal sealed class CodexSessionStartCommandValidator : Validator<CodexSessionStartCommand>
{
    public override void Validate(CodexSessionStartCommand command, ValidationErrors errors) =>
        errors.Require(ValidationRules.NotEmpty(command.SessionId), nameof(command.SessionId), "session_id cannot be empty.");
}

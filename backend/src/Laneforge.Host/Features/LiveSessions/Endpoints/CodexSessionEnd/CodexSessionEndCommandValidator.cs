namespace Laneforge.Host.Features.LiveSessions.Endpoints.CodexSessionEnd;

[SingletonService(typeof(IValidator<CodexSessionEndCommand>))]
internal sealed class CodexSessionEndCommandValidator : Validator<CodexSessionEndCommand>
{
    public override void Validate(CodexSessionEndCommand command, ValidationErrors errors) =>
        errors.Require(ValidationRules.NotEmpty(command.SessionId), nameof(command.SessionId), "session_id cannot be empty.");
}

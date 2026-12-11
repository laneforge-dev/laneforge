namespace Laneforge.Host.Features.SessionImports.Endpoints.ImportSessions;

[SingletonService(typeof(IValidator<ImportSessionsCommand>))]
internal sealed class ImportSessionsCommandValidator : Validator<ImportSessionsCommand>
{
    private const int MaximumSessions = 500;

    public override void Validate(ImportSessionsCommand command, ValidationErrors errors)
    {
        if (errors.Require(command.Sessions.Count > 0, nameof(command.Sessions), "Select at least one session to import."))
        {
            errors.Require(
                command.Sessions.Count <= MaximumSessions,
                nameof(command.Sessions),
                $"Import at most {MaximumSessions} sessions at once.");
            errors.Require(
                command.Sessions.All(session => ValidationRules.NotEmpty(session.ExternalSessionId)),
                nameof(command.Sessions),
                "Every session needs an external session id.");
        }
    }
}

using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Sessions.Observed.Import;

internal sealed class ImportSessionsValidator : IValidator<ImportSessionsCommand>
{
    private const int MaximumSessions = 500;

    public void Validate(ImportSessionsCommand command, ref ValidationErrors errors)
    {
        if (errors.Require(command.Sessions.Count > 0, nameof(command.Sessions), ValidationTexts.NoSessionSelected))
        {
            errors.Require(command.Sessions.Count <= MaximumSessions, nameof(command.Sessions), ValidationTexts.SelectionTooLarge(MaximumSessions));
            errors.Require(
                command.Sessions.All(session => ValidationRules.NotEmpty(session.ExternalSessionId) && ValidationRules.NotEmpty(session.AgentId)),
                nameof(command.Sessions),
                ValidationTexts.SessionIncomplete);
        }
    }
}

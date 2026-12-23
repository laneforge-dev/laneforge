using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Sessions.Observed.Details;

internal sealed class GetSessionImportDetailsValidator : IValidator<GetSessionImportDetailsQuery>
{
    public void Validate(GetSessionImportDetailsQuery query, ref ValidationErrors errors)
    {
        errors.Require(ValidationRules.NotEmpty(query.AgentId), nameof(query.AgentId), ValidationTexts.Required("Enter an agent id."));
        errors.Require(ValidationRules.NotEmpty(query.ExternalSessionId), nameof(query.ExternalSessionId), ValidationTexts.Required("Enter an external session id."));
    }
}

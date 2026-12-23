using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;
using Laneforge.App.Sessions.Persistence;

namespace Laneforge.App.Sessions.List;

internal sealed class GetSessionsValidator : IValidator<GetSessionsQuery>
{
    public void Validate(GetSessionsQuery query, ref ValidationErrors errors)
    {
        errors.Require(ValidationRules.InRange(query.Take, 1, GetSessionsQuery.MaximumTake), nameof(query.Take), ValidationTexts.OutOfRange("Take", 1, GetSessionsQuery.MaximumTake));
        errors.Require(query.After is null || AgentSessionListCursor.TryParse(query.After, out _), nameof(query.After), ValidationTexts.InvalidAfterCursor);
    }
}

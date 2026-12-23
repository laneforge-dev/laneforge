using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Sessions.GetEvents;

internal sealed class GetSessionEventsValidator : IValidator<GetSessionEventsQuery>
{
    public const int MaximumLimit = 1000;

    public void Validate(GetSessionEventsQuery query, ref ValidationErrors errors)
    {
        errors.Require(query.After is null or >= 0, nameof(query.After), ValidationTexts.Negative("After"));
        errors.Require(query.Before is null or >= 0, nameof(query.Before), ValidationTexts.Negative("Before"));
        errors.Require(query.After is null || query.Before is null, nameof(query.Before), ValidationTexts.Exclusive("after", "before"));
        errors.Require(ValidationRules.InRange(query.Limit, 1, MaximumLimit), nameof(query.Limit), ValidationTexts.OutOfRange("Limit", 1, MaximumLimit));
    }
}

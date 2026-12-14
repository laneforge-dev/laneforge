using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Sessions.GetEvents;

internal sealed class GetSessionEventsValidator : IValidator<GetSessionEventsQuery>
{
    public const int MaximumLimit = 1000;

    public void Validate(GetSessionEventsQuery query, ref ValidationErrors errors)
    {
        errors.Require(query.After is null or >= 0, nameof(query.After), "After cannot be negative.");
        errors.Require(query.Before is null or >= 0, nameof(query.Before), "Before cannot be negative.");
        errors.Require(query.After is null || query.Before is null, nameof(query.Before), "Use either after or before, not both.");
        errors.Require(ValidationRules.InRange(query.Limit, 1, MaximumLimit), nameof(query.Limit), $"Limit must be between 1 and {MaximumLimit}.");
    }
}

using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Sessions.PendingInputs.List;

internal sealed class GetPendingInputsValidator : IValidator<GetPendingInputsQuery>
{
    public const int DefaultLimit = 20;
    public const int MaximumLimit = 200;

    public void Validate(GetPendingInputsQuery query, ref ValidationErrors errors)
    {
        errors.Require(ValidationRules.IsDefined(query.State), nameof(query.State), "State must be open or resolved.");
        errors.Require(ValidationRules.InRange(query.Limit, 1, MaximumLimit), nameof(query.Limit), $"Limit must be between 1 and {MaximumLimit}.");
    }
}

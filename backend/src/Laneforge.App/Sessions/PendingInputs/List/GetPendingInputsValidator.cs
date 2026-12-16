using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.PendingInputs.List;

internal sealed class GetPendingInputsValidator : IValidator<GetPendingInputsQuery>
{
    public const int DefaultLimit = 20;
    public const int MaximumLimit = 200;

    public void Validate(GetPendingInputsQuery query, ref ValidationErrors errors)
    {
        errors.Require(ValidationRules.IsDefined(query.State), nameof(query.State), ValidationTexts.NotAllowed<PendingInputStateContract>("State"));
        errors.Require(ValidationRules.InRange(query.Limit, 1, MaximumLimit), nameof(query.Limit), ValidationTexts.OutOfRange("Limit", 1, MaximumLimit));
    }
}

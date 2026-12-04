using static Laneforge.Host.Features.Costs.Endpoints.GetCosts.GetCostsQueryValidator;

namespace Laneforge.Host.Features.Costs.Endpoints.GetBudgets;

[SingletonService(typeof(IValidator<GetBudgetsQuery>))]
internal sealed class GetBudgetsQueryValidator : Validator<GetBudgetsQuery>
{
    public override void Validate(GetBudgetsQuery query, ValidationErrors errors) =>
        errors.Require(
            ValidationRules.InRange(query.TimeZoneOffsetMinutes, -MaximumOffsetMinutes, MaximumOffsetMinutes),
            nameof(query.TimeZoneOffsetMinutes),
            $"Time zone offset must be between -{MaximumOffsetMinutes} and {MaximumOffsetMinutes} minutes.");
}
